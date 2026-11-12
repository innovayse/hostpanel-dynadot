using System.Text;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The order of a registration or of an incoming transfer.</summary>
/// <param name="Duration">The period in years.</param>
/// <param name="AuthCode">The authorization code of a transfer, or null for a registration. Secret.</param>
/// <param name="RegistrantContact">The registrant contact. Personal data.</param>
/// <param name="AdminContact">The administrative contact, the same person. Personal data.</param>
/// <param name="TechContact">The technical contact, the same person. Personal data.</param>
/// <param name="BillingContact">The billing contact, the same person. Personal data.</param>
/// <param name="NameServerList">The nameservers, or null for Dynadot's own.</param>
/// <param name="Privacy">The word of the privacy level.</param>
internal sealed record DynadotOrderWire(
    int Duration,
    string? AuthCode,
    DynadotContactWire RegistrantContact,
    DynadotContactWire AdminContact,
    DynadotContactWire TechContact,
    DynadotContactWire BillingContact,
    IReadOnlyList<string>? NameServerList,
    string Privacy)
{
    /// <summary>Prints the record without its code and contacts, so ToString never reveals them.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Duration = ").Append(Duration);
        builder.Append(", AuthCode = ").Append(AuthCode is null ? "null" : DynadotMask.Text);
        builder.Append(", Privacy = ").Append(Privacy);
        return true;
    }
}
