using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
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
/// The send and the read of the body each run under the deadline on the injected clock, and an answer longer than
/// <see cref="DynadotLimits.MaxResponseBytes"/>, announced or read, is not read to the end. An answer that did not come
/// from the address that was called, for example after a redirect, is not trusted. Rate limiting (429), a server error
/// (5xx), a missed deadline and a transport failure, including one that breaks while the body is read, leave the result
/// unknown, so they throw without keeping the cause, whose text can carry the address. Nothing here retries, because
/// the host retries an operation and every operation reads the state first. The bounded send and read are the SDK's
/// <see cref="PluginHttp"/>; this class only maps its faults to <see cref="DynadotApiException"/>.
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

    /// <summary>The host's transport, the only way the plugin reaches Dynadot.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The longest a send, and the longest a read of the body, may take.</summary>
    private readonly TimeSpan _deadline;

    /// <summary>The bounded send and read, on the clock the deadline runs on so a test can move it.</summary>
    private readonly PluginHttp _http;

    /// <summary>Initializes a new instance of the <see cref="DynadotHttp"/> class.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="deadline">The longest a send, and the longest a read of the body, may take.</param>
    /// <param name="time">The clock the deadline runs on.</param>
    public DynadotHttp(IPanelTransport transport, TimeSpan deadline, TimeProvider time)
    {
        _transport = transport;
        _deadline = deadline;
        _http = new PluginHttp(time);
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
        try
        {
            // The client is not disposed: the host owns the connection pool behind it.
            var client = _transport.CreateClient();
            using var request = Build(connection, call, requestId);
            using var response = await _http.SendAsync(client, request, _deadline, ct);
            PluginHttp.EnsureFinalHost(response, connection.BaseUri);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw Fault(call, DynadotUnavailableKind.RateLimited, (int)response.StatusCode, requestId);
            }

            if (DynadotStatusRanges.IsServerError(response.StatusCode))
            {
                throw Fault(call, DynadotUnavailableKind.ServerError, (int)response.StatusCode, requestId);
            }

            var body = await _http.ReadBoundedAsync(response, DynadotLimits.MaxResponseBytes, _deadline, ct);
            return new DynadotHttpReply(response.StatusCode, Encoding.UTF8.GetString(body), requestId);
        }
        catch (PluginHttpException exception)
        {
            // The helper keeps no cause, because the text of a transport failure can carry the address.
            throw Fault(call, KindOf(exception.Fault), null, requestId);
        }
    }

    /// <summary>Maps a fault of the SDK's HTTP helper to the kind of failure the plugin reports.</summary>
    /// <param name="fault">The fault.</param>
    /// <returns>The kind of failure.</returns>
    private static DynadotUnavailableKind KindOf(PluginHttpFault fault)
    {
        return fault switch
        {
            PluginHttpFault.TooLarge => DynadotUnavailableKind.TooLarge,
            PluginHttpFault.UnexpectedHost => DynadotUnavailableKind.RedirectedAway,
            PluginHttpFault.TimedOut => DynadotUnavailableKind.TimedOut,
            _ => DynadotUnavailableKind.Unreachable,
        };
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
}
