using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>The one mapping between the contact of the SDK and the contact Dynadot takes and gives.</summary>
internal static class DynadotContactMapper
{
    /// <summary>Writes a contact the way Dynadot takes it.</summary>
    /// <param name="contact">The contact, normalized and complete, so its phone number is in registry form.</param>
    /// <returns>The wire contact. Personal data.</returns>
    /// <exception cref="ArgumentException">The phone number of the contact is not in registry form.</exception>
    public static DynadotContactWire ToWire(RegistrarContact contact)
    {
        var phone = DynadotPhone.TryParse(contact.Phone)
            ?? throw new ArgumentException("The phone number must be in registry form.", nameof(contact));
        return new DynadotContactWire(
            contact.Organization,
            DynadotContacts.FullName(contact),
            contact.Email,
            phone.Number,
            phone.CountryCode,
            contact.Address1,
            contact.Address2,
            contact.City,
            NullWhenBlank(contact.State),
            contact.PostalCode,
            contact.Country);
    }

    /// <summary>Reads a contact Dynadot gave.</summary>
    /// <param name="wire">The wire contact. Personal data.</param>
    /// <returns>
    /// The contact, normalized, with the name split at its first space, or null when a member the documentation marks
    /// as required is missing.
    /// </returns>
    public static RegistrarContact? FromWire(DynadotContactWire wire)
    {
        if (Present(wire.Name) is not { } name
            || Present(wire.Email) is not { } email
            || Present(wire.PhoneCc) is not { } countryCode
            || Present(wire.PhoneNumber) is not { } number
            || Present(wire.Address1) is not { } address1
            || Present(wire.City) is not { } city
            || Present(wire.Zip) is not { } postalCode
            || Present(wire.Country) is not { } country)
        {
            return null;
        }

        var space = name.IndexOf(' ');
        var first = space < 0 ? name : name[..space];
        var last = space < 0 ? string.Empty : name[(space + 1)..].Trim();
        var phone = "+" + Digits(countryCode) + "." + Digits(number);
        return DynadotContacts.Normalize(new RegistrarContact(
            first,
            last,
            wire.Organization,
            email,
            phone,
            address1,
            wire.Address2,
            city,
            wire.State ?? string.Empty,
            postalCode,
            country));
    }

    /// <summary>Trims a text that must be present.</summary>
    /// <param name="text">The text, possibly null.</param>
    /// <returns>The trimmed text, or null when nothing is left.</returns>
    private static string? Present(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Trims an optional text for the wire.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The trimmed text, or null when nothing is left.</returns>
    private static string? NullWhenBlank(string text)
    {
        return Present(text);
    }

    /// <summary>Keeps the digits of a phone part, because the registry form has no separators.</summary>
    /// <param name="text">The part.</param>
    /// <returns>The digits.</returns>
    private static string Digits(string text)
    {
        return new string(text.Where(char.IsAsciiDigit).ToArray());
    }
}
