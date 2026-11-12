using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;

/// <summary>
/// Sends a call over the host's transport and reads the answer within limits. Every request is built here, so the key
/// is put in the authorization header of the request and nowhere else, the secret only signs the calls that need a
/// signature, and the address is the environment's own. Nothing secret is ever put in the address.
/// </summary>
/// <remarks>
/// The whole call, from the first byte sent to the last byte read, runs under one deadline on the injected clock, and
/// an answer longer than <see cref="DynadotLimits.MaxResponseBytes"/>, announced or read, is not read to the end. An
/// answer that did not come from the address that was called, for example after a redirect, is not trusted. Rate
/// limiting (429), a server error (5xx), a missed deadline and a transport failure, including one that breaks while the
/// body is read, leave the result unknown, so they throw without keeping the cause, whose text can carry the address.
/// Nothing here retries, because the host retries an operation and every operation reads the state first.
/// </remarks>
internal sealed class DynadotHttp
{
    /// <summary>The scheme of the authorization header.</summary>
    private const string AuthorizationScheme = "Bearer";

    /// <summary>The media type of every body, sent and expected.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The header that carries the tracking id of a call.</summary>
    private const string RequestIdHeader = "X-Request-ID";

    /// <summary>The header that carries the signature of a call.</summary>
    private const string SignatureHeader = "X-Signature";

    /// <summary>The size of the chunk the body is read in.</summary>
    private const int ReadChunkBytes = 8192;

    /// <summary>The host's transport, the only way the plugin reaches Dynadot.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The longest a whole call may take.</summary>
    private readonly TimeSpan _deadline;

    /// <summary>The clock the deadline runs on, so a test can move it.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="DynadotHttp"/> class.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock the deadline runs on.</param>
    public DynadotHttp(IPanelTransport transport, TimeSpan deadline, TimeProvider time)
    {
        _transport = transport;
        _deadline = deadline;
        _time = time;
    }

    /// <summary>Sends a call and reads the answer.</summary>
    /// <param name="connection">The account; its key goes in the authorization header.</param>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status and the body of an answer that is not rate limiting and not a server error.</returns>
    /// <exception cref="DynadotApiException">
    /// Dynadot limited the rate, failed, could not be reached, did not finish the answer before the deadline, answered
    /// from another address or answered more than the limit.
    /// </exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<DynadotHttpReply> SendAsync(DynadotConnection connection, DynadotCall call, CancellationToken ct)
    {
        var requestId = Guid.NewGuid().ToString("D");
        using var deadline = new CancellationTokenSource(_deadline, _time);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct, deadline.Token);
        try
        {
            // The client is not disposed: the host owns the connection pool behind it.
            var client = _transport.CreateClient();
            using var request = Build(connection, call, requestId);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
            RequireCalledAddress(connection, call, requestId, response);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw Fault(call, DynadotUnavailableKind.RateLimited, (int)response.StatusCode, requestId);
            }

            if (DynadotStatusRanges.IsServerError(response.StatusCode))
            {
                throw Fault(call, DynadotUnavailableKind.ServerError, (int)response.StatusCode, requestId);
            }

            var body = await ReadBodyAsync(call, requestId, response, limit.Token);
            return new DynadotHttpReply(response.StatusCode, body, requestId);
        }
        catch (DynadotApiException)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw Fault(call, DynadotUnavailableKind.TimedOut, null, requestId);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            // A refused address, a broken connection or a failed read means no answer arrived. The message of the
            // exception can carry the address, so it is not kept as an inner exception. Any other exception is a fault
            // of the plugin or the host and is not hidden as a network problem.
            throw Fault(call, DynadotUnavailableKind.Unreachable, null, requestId);
        }
    }

    /// <summary>Builds the exception of a call that got no usable answer.</summary>
    /// <param name="call">The call.</param>
    /// <param name="kind">Why no usable answer came.</param>
    /// <param name="status">The HTTP status, or null when none arrived.</param>
    /// <param name="requestId">The tracking id of the call.</param>
    /// <returns>The exception to throw.</returns>
    private static DynadotApiException Fault(
        DynadotCall call,
        DynadotUnavailableKind kind,
        int? status,
        string requestId)
    {
        return new DynadotApiException(call.Operation, kind, status, requestId);
    }

    /// <summary>
    /// Refuses an answer that did not come from the address that was called. The transport may follow a redirect, and
    /// the body of another host is not Dynadot's. An answer that does not report its address is refused too: the client
    /// always fills it in, so a missing one cannot be vouched for.
    /// </summary>
    /// <param name="connection">The account, which names the address.</param>
    /// <param name="call">The call.</param>
    /// <param name="requestId">The tracking id of the call.</param>
    /// <param name="response">The answer, whose body has not been read.</param>
    /// <exception cref="DynadotApiException">The answer came from another host or port, or not over https.</exception>
    private static void RequireCalledAddress(
        DynadotConnection connection,
        DynadotCall call,
        string requestId,
        HttpResponseMessage response)
    {
        var final = response.RequestMessage?.RequestUri;
        if (final is null
            || final.Scheme != Uri.UriSchemeHttps
            || !string.Equals(final.Host, connection.BaseUri.Host, StringComparison.OrdinalIgnoreCase)
            || final.Port != connection.BaseUri.Port)
        {
            throw Fault(call, DynadotUnavailableKind.RedirectedAway, (int)response.StatusCode, requestId);
        }
    }

    /// <summary>Builds the request of a call.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <param name="requestId">The tracking id of the call, a UUID as the documentation asks.</param>
    /// <returns>The request, which the caller disposes.</returns>
    private static HttpRequestMessage Build(DynadotConnection connection, DynadotCall call, string requestId)
    {
        var request = new HttpRequestMessage(call.Method, new Uri(connection.BaseUri, call.PathAndQuery));
        request.Headers.Authorization = new AuthenticationHeaderValue(AuthorizationScheme, connection.Key);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        request.Headers.Add(RequestIdHeader, requestId);
        if (call.JsonBody is not null)
        {
            // The type is set without a charset: the documentation names application/json alone as the value.
            request.Content = new StringContent(call.JsonBody, Encoding.UTF8);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(JsonMediaType);
        }

        if (call.Signed)
        {
            request.Headers.Add(
                SignatureHeader,
                DynadotSignature.Sign(connection, call.PathAndQuery, requestId, call.JsonBody ?? string.Empty));
        }

        return request;
    }

    /// <summary>Reads the body of an answer, and stops as soon as it is longer than the limit.</summary>
    /// <param name="call">The call.</param>
    /// <param name="requestId">The tracking id of the call.</param>
    /// <param name="response">The answer.</param>
    /// <param name="ct">The token that carries the deadline.</param>
    /// <returns>The body as text.</returns>
    /// <exception cref="DynadotApiException">The body is announced as longer than the limit, or is.</exception>
    private static async Task<string> ReadBodyAsync(
        DynadotCall call,
        string requestId,
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > DynadotLimits.MaxResponseBytes)
        {
            throw Fault(call, DynadotUnavailableKind.TooLarge, (int)response.StatusCode, requestId);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[ReadChunkBytes];
        while (true)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(), ct);
            if (read == 0)
            {
                return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
            }

            if (buffer.Length + read > DynadotLimits.MaxResponseBytes)
            {
                throw Fault(call, DynadotUnavailableKind.TooLarge, (int)response.StatusCode, requestId);
            }

            buffer.Write(chunk, 0, read);
        }
    }
}
