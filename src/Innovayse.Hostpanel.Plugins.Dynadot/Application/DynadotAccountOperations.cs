using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The operations about the account itself: whether the host can reach Dynadot with its key, and the status the
/// Integrations page shows for it.
/// </summary>
internal sealed class DynadotAccountOperations
{
    /// <summary>The detail of a status whose key or secret is missing or not usable.</summary>
    private const string NotConfiguredDetail = "The API key or the API secret is missing or not usable.";

    /// <summary>The detail of a status whose key or secret Dynadot refused.</summary>
    private const string AuthenticationFailedDetail = "Dynadot refused the API key or the API secret.";

    /// <summary>The detail of a status for a Dynadot that did not give a usable answer.</summary>
    private const string UnreachableDetail = "Dynadot could not be reached.";

    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Where a failed test is recorded, by exception type only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="DynadotAccountOperations"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    /// <param name="logger">Where a failed test is recorded.</param>
    public DynadotAccountOperations(IDynadotApi api, ILogger logger)
    {
        _api = api;
        _logger = logger;
    }

    /// <summary>
    /// Tests the connection. A Dynadot that cannot be reached is the answer this operation exists to give, so it is an
    /// outcome here and not an exception; a cancelled call still throws.
    /// </summary>
    /// <param name="context">The account to test.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Connected when Dynadot accepts the key and the signature, not configured when the key or the secret is
    /// missing or the test mode and the address disagree, authentication failed when Dynadot refuses the key,
    /// otherwise unreachable.
    /// </returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(context.Connection) is not { } connection)
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured);
        }

        try
        {
            var reply = await _api.GetAccountAsync(connection, ct);
            if (reply.Failure is null)
            {
                return PanelConnectionTestResult.Connected(null, null);
            }

            return PanelConnectionTestResult.Failed(
                reply.Failure == DynadotFailure.AccessDenied
                    ? PanelConnectionOutcome.AuthenticationFailed
                    : PanelConnectionOutcome.Unreachable);
        }
        catch (DynadotApiException exception)
        {
            // Only the kind is logged: it already says what went wrong, and nothing else may reach the log line.
            _logger.LogWarning("The Dynadot connection test failed with {Kind}.", exception.Kind);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }

    /// <summary>
    /// Reports how well the plugin works for the saved account: the connection test, read as a health. The detail
    /// names the outcome and nothing else, so no key, no secret and no answer of Dynadot reaches the Integrations
    /// page.
    /// </summary>
    /// <param name="connection">The account as the saved settings describe it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Healthy when Dynadot accepts the key and the signature, otherwise unavailable and why.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The connection test answered an outcome this code does not know.
    /// </exception>
    public async Task<PluginStatusReport> GetStatusAsync(RegistrarConnection connection, CancellationToken ct)
    {
        var test = await TestConnectionAsync(new RegistrarTestConnectionContext(connection), ct);
        return test.Outcome switch
        {
            PanelConnectionOutcome.Connected => new PluginStatusReport(PluginHealth.Healthy),
            PanelConnectionOutcome.NotConfigured => new PluginStatusReport(
                PluginHealth.Unavailable,
                NotConfiguredDetail),
            PanelConnectionOutcome.AuthenticationFailed => new PluginStatusReport(
                PluginHealth.Unavailable,
                AuthenticationFailedDetail),
            PanelConnectionOutcome.Unreachable => new PluginStatusReport(PluginHealth.Unavailable, UnreachableDetail),
            _ => throw new ArgumentOutOfRangeException(nameof(connection), test.Outcome, "Not a known outcome."),
        };
    }
}
