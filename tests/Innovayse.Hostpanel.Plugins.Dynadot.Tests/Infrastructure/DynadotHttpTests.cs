using System.Net;
using Hostpanel.Sdk.Plugins.Http;
using System.Security.Cryptography;
using System.Text;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Infrastructure;

/// <summary>
/// The HTTP layer: where the key goes, what is signed, which address answers, and what happens to a slow, long,
/// redirected, limited or broken answer.
/// </summary>
public sealed class DynadotHttpTests
{
    /// <summary>Builds the HTTP layer over a handler.</summary>
    /// <param name="handler">The handler that answers every request.</param>
    /// <param name="time">The clock, or null for a new one.</param>
    /// <returns>The layer.</returns>
    private static DynadotHttp Http(HttpMessageHandler handler, FakeTimeProvider? time = null)
    {
        return new DynadotHttp(
            new FakeTransport(handler),
            DynadotHarness.Deadline,
            time ?? new FakeTimeProvider(DynadotHarness.Now));
    }

    /// <summary>Builds a call that reads a domain.</summary>
    /// <param name="signed">Whether the call is signed.</param>
    /// <returns>The call.</returns>
    private static DynadotCall Get(bool signed = true)
    {
        return new DynadotCall(
            DynadotOperations.GetDomain,
            HttpMethod.Get,
            "/restful/v2/domains/example.com",
            "example.com",
            signed);
    }

    /// <summary>Computes the signature the documentation describes, without the code under test.</summary>
    /// <param name="path">The path and query.</param>
    /// <param name="requestId">The request id.</param>
    /// <param name="body">The body.</param>
    /// <returns>The signature.</returns>
    private static string Expected(string path, string requestId, string body)
    {
        var text = DynadotHarness.Key + "\n" + path + "\n" + requestId + "\n" + body;
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(DynadotHarness.Secret));
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>The key is a bearer token in the header, the secret is never sent, the address holds neither.</summary>
    [Fact]
    public async Task SendAsync_Request_CarriesTheKeyOnlyInTheAuthorizationHeader()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");
        var call = new DynadotCall(
            DynadotOperations.SetLock,
            HttpMethod.Put,
            "/restful/v2/domains/example.com/domain_lock",
            "example.com",
            true,
            "{\"lock\":true}");

        await Http(handler).SendAsync(DynadotHarness.CheckedConnection(), call, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("Bearer " + DynadotHarness.Key, request.Authorization);
        Assert.Equal("api.dynadot.com", request.Host);
        Assert.DoesNotContain(DynadotHarness.Key, request.PathAndQuery, StringComparison.Ordinal);
        Assert.DoesNotContain(DynadotHarness.Secret, request.PathAndQuery, StringComparison.Ordinal);
        Assert.DoesNotContain(DynadotHarness.Secret, request.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(DynadotHarness.Secret, request.Signature, StringComparison.Ordinal);
        Assert.Equal("application/json", request.ContentType);
    }

    /// <summary>A signed call carries the documented signature and a request id in the form of a UUID.</summary>
    [Fact]
    public async Task SendAsync_SignedCall_CarriesTheDocumentedSignature()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");
        var call = new DynadotCall(
            DynadotOperations.SetLock,
            HttpMethod.Put,
            "/restful/v2/domains/example.com/domain_lock",
            "example.com",
            true,
            "{\"lock\":true}");

        await Http(handler).SendAsync(DynadotHarness.CheckedConnection(), call, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.True(Guid.TryParseExact(request.RequestId, "D", out _));
        Assert.Equal(Expected(call.PathAndQuery, request.RequestId, "{\"lock\":true}"), request.Signature);
    }

    /// <summary>A call the documentation does not ask a signature for is sent without one.</summary>
    [Fact]
    public async Task SendAsync_UnsignedCall_CarriesNoSignature()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");

        await Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(false), CancellationToken.None);

        Assert.Equal(string.Empty, Assert.Single(handler.Requests).Signature);
    }

    /// <summary>A signature of a call without a body signs an empty text for the body.</summary>
    [Fact]
    public async Task SendAsync_SignedCallWithoutBody_SignsAnEmptyBody()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.OK, "{}");

        await Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(Expected("/restful/v2/domains/example.com", request.RequestId, string.Empty), request.Signature);
    }

    /// <summary>Rate limiting and server errors throw with their own kinds, and the message holds no body.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="expected">The expected kind, as its number.</param>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 1)]
    [InlineData(HttpStatusCode.InternalServerError, 2)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 2)]
    public async Task SendAsync_LimitedOrFailing_ThrowsWithTheKind(HttpStatusCode status, int expected)
    {
        var handler = ScriptedHandler.Always(status, "{\"error\":{\"description\":\"jane@example.test\"}}");

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal((DynadotUnavailableKind)expected, thrown.Kind);
        Assert.Contains("HTTP " + (int)status, thrown.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("jane@example.test", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>An answer that came from another host, port or scheme is not trusted.</summary>
    /// <param name="address">The address the answer claims to come from.</param>
    [Theory]
    [InlineData("https://other.example.net/restful/v2/domains/example.com")]
    [InlineData("https://api.dynadot.com:8443/restful/v2/domains/example.com")]
    [InlineData("http://api.dynadot.com/restful/v2/domains/example.com")]
    public async Task SendAsync_AnswerFromAnotherAddress_ThrowsRedirectedAway(string address)
    {
        var handler = new ScriptedHandler((_, _) =>
        {
            var response = ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
            response.RequestMessage = new HttpRequestMessage(HttpMethod.Get, address);
            return Task.FromResult(response);
        });

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.RedirectedAway, thrown.Kind);
        Assert.DoesNotContain("other.example.net", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A transport failure is wrapped without its message and without an inner exception.</summary>
    [Fact]
    public async Task SendAsync_TransportFailure_IsWrappedWithoutTheCause()
    {
        var handler = new ScriptedHandler((_, _) =>
            throw new HttpRequestException("failed to reach https://leaked.example.net/secret"));

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unreachable, thrown.Kind);
        Assert.Null(thrown.InnerException);
        Assert.DoesNotContain("leaked", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A fault that is not a network fault is not hidden as one.</summary>
    [Fact]
    public async Task SendAsync_FaultThatIsNotANetworkFault_IsNotWrapped()
    {
        var handler = new ScriptedHandler((_, _) => throw new InvalidOperationException("a bug"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));
    }

    /// <summary>A connection that breaks while the body is read is an unreachable Dynadot, without its cause.</summary>
    [Fact]
    public async Task SendAsync_BodyReadBreaks_IsUnreachableWithoutTheCause()
    {
        var handler = new ScriptedHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new BrokenStream()),
        }));

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unreachable, thrown.Kind);
        Assert.Null(thrown.InnerException);
        Assert.DoesNotContain("leaked", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>A call that does not finish before the deadline throws as timed out, with no status.</summary>
    [Fact]
    public async Task SendAsync_NoAnswerBeforeTheDeadline_ThrowsTimedOut()
    {
        var handler = new ScriptedHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
        });
        var time = new FakeTimeProvider(DynadotHarness.Now);
        var pending = Http(handler, time).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None);

        time.Advance(DynadotHarness.Deadline);

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(() => pending);
        Assert.Equal(DynadotUnavailableKind.TimedOut, thrown.Kind);
        Assert.Contains("no answer", thrown.Message, StringComparison.Ordinal);
    }

    /// <summary>The deadline also covers the body: a body that never ends is cut off when the time is up.</summary>
    [Fact]
    public async Task SendAsync_BodyThatStalls_ThrowsTimedOutAtTheDeadline()
    {
        var stalling = new StallingStream();
        var handler = new ScriptedHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(stalling),
        }));
        var time = new FakeTimeProvider(DynadotHarness.Now);
        var pending = Http(handler, time).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None);
        await stalling.ReadEntered;

        time.Advance(DynadotHarness.Deadline);

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(() => pending);
        Assert.Equal(DynadotUnavailableKind.TimedOut, thrown.Kind);
    }

    /// <summary>A call short of its deadline keeps waiting, and a caller that cancels gets a cancellation.</summary>
    [Fact]
    public async Task SendAsync_ClockShortOfTheDeadline_KeepsWaitingAndCallerCancellationStaysACancellation()
    {
        var handler = new ScriptedHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return ScriptedHandler.Reply(HttpStatusCode.OK, "{}");
        });
        using var source = new CancellationTokenSource();
        var time = new FakeTimeProvider(DynadotHarness.Now);
        var pending = Http(handler, time).SendAsync(DynadotHarness.CheckedConnection(), Get(), source.Token);

        time.Advance(DynadotHarness.Deadline - TimeSpan.FromSeconds(1));

        Assert.False(pending.IsCompleted);
        await source.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    /// <summary>A body that never ends is not read to the end: the read stops at the limit.</summary>
    [Fact]
    public async Task SendAsync_EndlessBody_StopsAtTheLimit()
    {
        var endless = new EndlessStream();
        var handler = new ScriptedHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(endless),
        }));

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.TooLarge, thrown.Kind);
        Assert.True(endless.BytesServed <= DynadotLimits.MaxResponseBytes + 16384, "The reader went past the limit.");
    }

    /// <summary>An answer that announces a length over the limit is refused before its body is read.</summary>
    [Fact]
    public async Task SendAsync_AnnouncedLengthOverTheLimit_ThrowsWithoutReadingTheBody()
    {
        var endless = new EndlessStream();
        var handler = new ScriptedHandler((_, _) =>
        {
            var content = new StreamContent(endless);
            content.Headers.ContentLength = DynadotLimits.MaxResponseBytes + 1L;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.TooLarge, thrown.Kind);
        Assert.Equal(0, endless.BytesServed);
    }

    /// <summary>An answer of a normal size is read whole and its status is kept.</summary>
    [Fact]
    public async Task SendAsync_NormalAnswer_IsReadWhole()
    {
        var handler = ScriptedHandler.Always(HttpStatusCode.Conflict, "{\"code\":409}");

        var reply = await Http(handler).SendAsync(DynadotHarness.CheckedConnection(), Get(), CancellationToken.None);

        Assert.Equal(HttpStatusCode.Conflict, reply.Status);
        Assert.Equal("{\"code\":409}", reply.Body);
        Assert.False(reply.IsSuccess);
        Assert.DoesNotContain("409}", reply.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The plugin reads a 3xx answer and decides itself, so it relies on a client that does not follow redirects;
    /// the SDK contract proves that the kind of client a host hands out returns the redirect as it is.
    /// </summary>
    /// <returns>A task that finishes when the check has run.</returns>
    [Fact]
    public async Task Transport_Client_DoesNotFollowARedirect()
    {
        await PluginHttpContract.AssertRedirectIsNotFollowedAsync(
            () => new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }));
    }
}
