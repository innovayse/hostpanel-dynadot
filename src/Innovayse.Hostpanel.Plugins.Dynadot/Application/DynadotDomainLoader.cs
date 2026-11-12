using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// Reads the state Dynadot holds before an operation changes it. Every change starts here, so a repeat finds the work
/// already done and is answered as such, and a domain the account does not hold is told apart from a refusal.
/// </summary>
internal sealed class DynadotDomainLoader
{
    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Initializes a new instance of the <see cref="DynadotDomainLoader"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    public DynadotDomainLoader(IDynadotApi api)
    {
        _api = api;
    }

    /// <summary>Reads what the account holds for a domain.</summary>
    /// <param name="raw">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The domain, or the failure: access denied for an account that is not configured, not found for a name that
    /// cannot be a domain or a domain the account does not hold, or the refusal of Dynadot.
    /// </returns>
    public async Task<DynadotLoaded<DynadotDomainInfo>> LoadDomainAsync(
        RegistrarConnection raw,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(raw) is not { } connection)
        {
            return DynadotLoaded<DynadotDomainInfo>.Failed(DynadotFailure.AccessDenied);
        }

        if (DynadotDomainName.TryParse(domain.Name) is not { } name)
        {
            return DynadotLoaded<DynadotDomainInfo>.Failed(DynadotFailure.NotFound);
        }

        var reply = await _api.GetDomainAsync(connection, name, ct);
        return reply.Failure is { } failure
            ? DynadotLoaded<DynadotDomainInfo>.Failed(failure)
            : DynadotLoaded<DynadotDomainInfo>.Found(connection, name, reply.Value);
    }
}
