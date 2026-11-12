using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>A registration the plugin is about to order, checked and complete.</summary>
/// <param name="Domain">The domain.</param>
/// <param name="Years">The period, within the limits.</param>
/// <param name="Privacy">Whether the registrant's details are hidden in the public WHOIS record.</param>
/// <param name="Nameservers">The nameservers, checked; empty for Dynadot's own.</param>
/// <param name="Contact">The registrant contact, normalized and complete. Personal data: printed masked.</param>
internal sealed record DynadotPurchase(
    DynadotDomainName Domain,
    int Years,
    bool Privacy,
    IReadOnlyList<string> Nameservers,
    RegistrarContact Contact);
