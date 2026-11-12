using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>The connection test answers instead of throwing, and says why in the outcome and the log.</summary>
public sealed class DynadotConnectionTestTests
{
    /// <summary>The address of the live API, which a test mode must not accept.</summary>
    private const string LiveAddress = "https://api.dynadot.com";

    /// <summary>Builds the context of a test of the harness's account.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="connection">The account to test, or null for the harness's own.</param>
    /// <returns>The context.</returns>
    private static RegistrarTestConnectionContext Test(DynadotHarness harness, RegistrarConnection? connection = null)
    {
        return new RegistrarTestConnectionContext(connection ?? harness.Connection());
    }

    /// <summary>A key and a secret Dynadot accepts are connected, with no made up figures.</summary>
    [Fact]
    public async Task TestConnectionAsync_GoodKeyAndSecret_IsConnected()
    {
        var harness = new DynadotHarness();

        var result = await harness.Plugin.TestConnectionAsync(Test(harness), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Null(result.Version);
        Assert.Null(result.AccountCount);
        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal("/restful/v2/accounts/info", request.PathAndQuery);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(0, harness.Server.BadSignatures);
    }

    /// <summary>A wrong key and a wrong secret are authentication failures.</summary>
    [Fact]
    public async Task TestConnectionAsync_WrongKeyOrSecret_IsAuthenticationFailed()
    {
        var harness = new DynadotHarness();

        var wrongKey = await harness.Plugin.TestConnectionAsync(
            Test(harness, harness.Connection() with { AccountName = "other-key" }),
            CancellationToken.None);
        var wrongSecret = await harness.Plugin.TestConnectionAsync(
            Test(harness, harness.Connection() with { ApiKey = "wrong-secret" }),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, wrongKey.Outcome);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, wrongSecret.Outcome);
        Assert.All(
            harness.Logger.Entries,
            entry => Assert.DoesNotContain("wrong-secret", entry.Message, StringComparison.Ordinal));
    }

    /// <summary>A missing key, or an address that does not fit the mode, is not configured.</summary>
    [Fact]
    public async Task TestConnectionAsync_UnusableAccount_IsNotConfiguredAndSendsNothing()
    {
        var harness = new DynadotHarness();

        var missing = await harness.Plugin.TestConnectionAsync(
            Test(harness, new RegistrarConnection(null, null, null, null, false)),
            CancellationToken.None);
        var mixed = await harness.Plugin.TestConnectionAsync(
            Test(harness, new RegistrarConnection(DynadotHarness.Key, DynadotHarness.Secret, LiveAddress, null, true)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, missing.Outcome);
        Assert.Equal(PanelConnectionOutcome.NotConfigured, mixed.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Rate limiting, a server error and a redirect are an unreachable Dynadot, never an exception.</summary>
    /// <param name="status">The HTTP status.</param>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Found)]
    public async Task TestConnectionAsync_NoUsableAnswer_IsUnreachableAndNeverThrows(HttpStatusCode status)
    {
        var harness = new DynadotHarness();
        harness.Server.Fail = status;

        var result = await harness.Plugin.TestConnectionAsync(Test(harness), CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
        Assert.DoesNotContain(
            harness.Logger.Entries,
            entry => entry.Message.Contains(DynadotHarness.Secret, StringComparison.Ordinal));
    }

    /// <summary>The test mode reaches the sandbox host only.</summary>
    [Fact]
    public async Task TestConnectionAsync_TestMode_CallsTheSandboxHost()
    {
        var harness = new DynadotHarness();

        await harness.Plugin.TestConnectionAsync(Test(harness, harness.Connection(true)), CancellationToken.None);

        Assert.Equal("api-sandbox.dynadot.com", Assert.Single(harness.Server.Requests).Host);
    }

    /// <summary>A failed test is logged by the kind of the failure and nothing else.</summary>
    [Fact]
    public async Task TestConnectionAsync_Unreachable_LogsTheKindOnly()
    {
        var harness = new DynadotHarness();
        harness.Server.Fail = HttpStatusCode.ServiceUnavailable;

        await harness.Plugin.TestConnectionAsync(Test(harness), CancellationToken.None);

        var line = Assert.Single(harness.Logger.MessagesAt(LogLevel.Warning));
        Assert.Contains("ServerError", line, StringComparison.Ordinal);
    }
}
