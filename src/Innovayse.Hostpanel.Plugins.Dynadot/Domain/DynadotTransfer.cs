using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>An incoming transfer the plugin is about to order, checked and complete.</summary>
/// <param name="Domain">The domain.</param>
/// <param name="EppCode">The authorization code of the current registrar. Secret: printed masked.</param>
/// <param name="Privacy">Whether the registrant's details are hidden in the public WHOIS record.</param>
/// <param name="Contact">The registrant contact, normalized and complete. Personal data: printed masked.</param>
internal sealed record DynadotTransfer(
    DynadotDomainName Domain,
    string EppCode,
    bool Privacy,
    RegistrarContact Contact)
{
    /// <summary>Prints the record without its authorization code, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Domain = ").Append(Domain);
        builder.Append(", EppCode = ").Append(SecretMask.Text);
        builder.Append(", Privacy = ").Append(Privacy);
        builder.Append(", Contact = ").Append(Contact);
        return true;
    }
}
