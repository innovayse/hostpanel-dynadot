using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>The operation about the account itself: whether the host can reach Dynadot with its key.</summary>
internal sealed class DynadotAccountOperations
{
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
}
