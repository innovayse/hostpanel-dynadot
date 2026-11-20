using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Innovayse.Hostpanel.Plugins.Dynadot.Application;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>
/// The status the Integrations page shows is the connection test of the saved account, read as a health, and it
/// reveals neither the secret nor anything Dynadot wrote.
/// </summary>
public sealed class DynadotStatusTests
{
    /// <summary>Builds the configuration the host keeps the saved settings in.</summary>
    /// <param name="key">The saved API key, or null for none.</param>
    /// <param name="secret">The saved API secret, or null for none.</param>
    /// <param name="testMode">The saved text of the switch, or null for none.</param>
    /// <returns>The configuration, with each setting under its integration key.</returns>
    private static IConfiguration Saved(string? key, string? secret, string? testMode = null)
    {
        var prefix = "integration:" + DynadotRegistrarPlugin.PluginId + ":";
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [prefix + DynadotSettings.ApiKeyKey] = key,
                [prefix + DynadotSettings.ApiSecretKey] = secret,
                [prefix + DynadotSettings.TestModeKey] = testMode,
            })
            .Build();
    }

    /// <summary>Builds the plugin over the fake Dynadot with the given saved settings.</summary>
    /// <param name="server">The fake Dynadot.</param>
    /// <param name="configuration">The saved settings.</param>
    /// <returns>The plugin.</returns>
    private static DynadotRegistrarPlugin PluginOver(FakeDynadotServer server, IConfiguration configuration)
    {
        return new DynadotRegistrarPlugin(
            configuration,
            new RecordingLogger<DynadotRegistrarPlugin>(),
            new FakeTransport(server),
            DynadotHarness.Deadline,
            new FakeTimeProvider(DynadotHarness.Now));
    }

    /// <summary>The plugin is the optional status capability of the SDK, which the host looks for.</summary>
    [Fact]
    public void Plugin_ImplementsThePluginStatusCapability()
    {
        var harness = new DynadotHarness();

        Assert.IsAssignableFrom<IPluginStatus>(harness.Plugin);
    }

    /// <summary>A saved account Dynadot accepts is healthy, and only the one read of the test is sent.</summary>
    [Fact]
    public async Task GetStatusAsync_SavedAccountIsAccepted_IsHealthy()
    {
        var server = new FakeDynadotServer(DynadotHarness.Key, DynadotHarness.Secret);
        var plugin = PluginOver(server, Saved(DynadotHarness.Key, DynadotHarness.Secret));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Null(report.Detail);
        var request = Assert.Single(server.Requests);
        Assert.Equal("/restful/v2/accounts/info", request.PathAndQuery);
        Assert.Equal(0, server.BadSignatures);
    }

    /// <summary>With the switch on, the status reads the sandbox host and never the live one.</summary>
    [Fact]
    public async Task GetStatusAsync_TestModeSaved_ReadsTheSandbox()
    {
        var server = new FakeDynadotServer(DynadotHarness.Key, DynadotHarness.Secret);
        var plugin = PluginOver(server, Saved(DynadotHarness.Key, DynadotHarness.Secret, "true"));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Equal("api-sandbox.dynadot.com", Assert.Single(server.Requests).Host);
    }

    /// <summary>A secret Dynadot refuses is unavailable, and the detail repeats no secret and no key.</summary>
    [Fact]
    public async Task GetStatusAsync_SecretIsRefused_IsUnavailableAndRevealsNothing()
    {
        var server = new FakeDynadotServer(DynadotHarness.Key, DynadotHarness.Secret);
        var plugin = PluginOver(server, Saved(DynadotHarness.Key, "wrong-secret"));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.False(string.IsNullOrWhiteSpace(report.Detail));
        Assert.DoesNotContain("wrong-secret", report.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(DynadotHarness.Key, report.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Nothing saved is unavailable and nothing is sent.</summary>
    [Fact]
    public async Task GetStatusAsync_NothingSaved_IsUnavailableAndSendsNothing()
    {
        var server = new FakeDynadotServer(DynadotHarness.Key, DynadotHarness.Secret);
        var plugin = PluginOver(server, Saved(null, null));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.False(string.IsNullOrWhiteSpace(report.Detail));
        Assert.Empty(server.Requests);
    }

    /// <summary>A Dynadot that gives no usable answer is unavailable.</summary>
    [Fact]
    public async Task GetStatusAsync_NoUsableAnswer_IsUnavailable()
    {
        var server = new FakeDynadotServer(DynadotHarness.Key, DynadotHarness.Secret)
        {
            Fail = HttpStatusCode.ServiceUnavailable,
        };
        var plugin = PluginOver(server, Saved(DynadotHarness.Key, DynadotHarness.Secret));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.False(string.IsNullOrWhiteSpace(report.Detail));
    }
}
