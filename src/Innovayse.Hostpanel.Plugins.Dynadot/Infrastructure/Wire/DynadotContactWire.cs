using System.Text;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>A contact as Dynadot takes and gives it. Every member is personal data, so none is printed.</summary>
/// <param name="Organization">The organization.</param>
/// <param name="Name">The name of the contact owner, in one text.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="PhoneNumber">The phone number without its country code.</param>
/// <param name="PhoneCc">The country code of the phone number, digits only.</param>
/// <param name="Address1">The first address line.</param>
/// <param name="Address2">The second address line.</param>
/// <param name="City">The city.</param>
/// <param name="State">The state or region.</param>
/// <param name="Zip">The postal code.</param>
/// <param name="Country">The two letter country code.</param>
internal sealed record DynadotContactWire(
    string? Organization,
    string? Name,
    string? Email,
    string? PhoneNumber,
    string? PhoneCc,
    string? Address1,
    string? Address2,
    string? City,
    string? State,
    string? Zip,
    string? Country)
{
    /// <summary>Prints the record without its members, so the generated ToString never reveals a contact.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Contact = ").Append(DynadotMask.Text);
        return true;
    }
}
