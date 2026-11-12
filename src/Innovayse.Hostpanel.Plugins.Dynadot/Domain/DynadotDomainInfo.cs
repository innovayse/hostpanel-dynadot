using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>What Dynadot holds for one domain of the account.</summary>
/// <param name="Name">The domain.</param>
/// <param name="Status">What the status word means for an order that is waiting.</param>
/// <param name="ExpiresAt">When the registration ends, or null when Dynadot did not say.</param>
/// <param name="RenewOption">The renewal setting, or null when Dynadot did not say.</param>
/// <param name="Privacy">The WHOIS privacy level, or null when Dynadot did not say.</param>
/// <param name="Locked">Whether the registrar lock is on, or null when Dynadot did not say.</param>
/// <param name="ZoneHosted">Whether Dynadot hosts the zone, the only case in which its records are the zone's.</param>
/// <param name="Nameservers">The nameservers in lower case, in the order Dynadot lists them.</param>
/// <param name="Records">The records of the zone that the plugin can represent, in Dynadot's order.</param>
/// <param name="RegistrantContactId">The id of the registrant contact, or null when Dynadot did not say.</param>
internal sealed record DynadotDomainInfo(
    DynadotDomainName Name,
    DynadotDomainStatus Status,
    DateTimeOffset? ExpiresAt,
    DynadotRenewOption? RenewOption,
    DynadotPrivacy? Privacy,
    bool? Locked,
    bool ZoneHosted,
    IReadOnlyList<string> Nameservers,
    IReadOnlyList<RegistrarDnsRecord> Records,
    int? RegistrantContactId);
