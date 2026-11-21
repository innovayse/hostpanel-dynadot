using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>What the plugin checks and fixes about a contact before it compares it or sends it.</summary>
internal static class DynadotContacts
{
    /// <summary>The length of an ISO 3166 alpha-2 country code.</summary>
    private const int CountryCodeLength = 2;

    /// <summary>
    /// Tells whether a contact has every field Dynadot cannot register a domain without. The documented contact needs a
    /// name, an e-mail address, a phone number in two parts, a street, a city, a postal code and a country; the state
    /// is optional there. A contact without one is refused before anything is sent to Dynadot.
    /// </summary>
    /// <param name="contact">The contact. Personal data: it is read here and never written anywhere.</param>
    /// <returns>
    /// True when names, e-mail, street, city and postal code are filled, the phone is in registry form and the country
    /// is two letters.
    /// </returns>
    public static bool IsComplete(RegistrarContact contact)
    {
        var country = contact.Country.Trim();
        return country.Length == CountryCodeLength
            && country.All(char.IsAsciiLetter)
            && DynadotPhone.TryParse(contact.Phone) is not null
            && !string.IsNullOrWhiteSpace(contact.FirstName)
            && !string.IsNullOrWhiteSpace(contact.LastName)
            && !string.IsNullOrWhiteSpace(contact.Email)
            && !string.IsNullOrWhiteSpace(contact.Address1)
            && !string.IsNullOrWhiteSpace(contact.City)
            && !string.IsNullOrWhiteSpace(contact.PostalCode);
    }

    /// <summary>Tells whether the registrant and every role contact an order carries are complete.</summary>
    /// <param name="registrant">The registrant contact. Personal data.</param>
    /// <param name="roles">The role contacts the host sent; a role without one is the registrant.</param>
    /// <returns>True when each of the four contacts passes <see cref="IsComplete"/>.</returns>
    public static bool AreComplete(RegistrarContact registrant, RegistrarRoleContacts roles)
    {
        return IsComplete(registrant)
            && IsComplete(roles.AdminOr(registrant))
            && IsComplete(roles.TechnicalOr(registrant))
            && IsComplete(roles.BillingOr(registrant));
    }

    /// <summary>Gives every role its contact, normalized; a role the host sent none for gets the registrant.</summary>
    /// <param name="registrant">The registrant contact. Personal data.</param>
    /// <param name="roles">The role contacts the host sent.</param>
    /// <returns>The four contacts.</returns>
    public static DynadotRoleContacts RolesOf(RegistrarContact registrant, RegistrarRoleContacts roles)
    {
        return new DynadotRoleContacts(
            Normalize(registrant),
            Normalize(roles.AdminOr(registrant)),
            Normalize(roles.TechnicalOr(registrant)),
            Normalize(roles.BillingOr(registrant)));
    }

    /// <summary>Tells whether any role has a contact of its own, other than the registrant.</summary>
    /// <param name="roles">The four contacts, normalized.</param>
    /// <returns>True when the admin, technical or billing contact differs from the registrant.</returns>
    public static bool HasSeparateRoles(DynadotRoleContacts roles)
    {
        return !Same(roles.Registrant, roles.Admin)
            || !Same(roles.Registrant, roles.Technical)
            || !Same(roles.Registrant, roles.Billing);
    }

    /// <summary>Puts a contact in one form, so a contact from the host and one from Dynadot can be compared.</summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>
    /// The contact with every text trimmed, an empty organization or second address line as null, and the country in
    /// upper case.
    /// </returns>
    public static RegistrarContact Normalize(RegistrarContact contact)
    {
        return new RegistrarContact(
            contact.FirstName.Trim(),
            contact.LastName.Trim(),
            NullWhenBlank(contact.Organization),
            contact.Email.Trim(),
            contact.Phone.Trim(),
            contact.Address1.Trim(),
            NullWhenBlank(contact.Address2),
            contact.City.Trim(),
            contact.State.Trim(),
            contact.PostalCode.Trim(),
            contact.Country.Trim().ToUpperInvariant());
    }

    /// <summary>
    /// Writes the name of a contact in one text, as Dynadot keeps it: the contact has one name field, so the first and
    /// the last name are joined with a space.
    /// </summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The name, trimmed.</returns>
    public static string FullName(RegistrarContact contact)
    {
        return (contact.FirstName.Trim() + " " + contact.LastName.Trim()).Trim();
    }

    /// <summary>
    /// Tells whether two contacts are the same person and address. They are compared as Dynadot keeps a contact, so a
    /// name split at another space, and a phone number written with another separator, are still the same.
    /// </summary>
    /// <param name="first">The first contact, normalized.</param>
    /// <param name="second">The second contact, normalized.</param>
    /// <returns>True when every field agrees; the e-mail address ignores case.</returns>
    public static bool Same(RegistrarContact first, RegistrarContact second)
    {
        return FullName(first) == FullName(second)
            && first.Organization == second.Organization
            && string.Equals(first.Email, second.Email, StringComparison.OrdinalIgnoreCase)
            && PhoneText(first) == PhoneText(second)
            && first.Address1 == second.Address1
            && first.Address2 == second.Address2
            && first.City == second.City
            && first.State == second.State
            && first.PostalCode == second.PostalCode
            && first.Country == second.Country;
    }

    /// <summary>Writes the phone number of a contact in registry form when it is one, otherwise as it is.</summary>
    /// <param name="contact">The contact. Personal data.</param>
    /// <returns>The number.</returns>
    private static string PhoneText(RegistrarContact contact)
    {
        return DynadotPhone.TryParse(contact.Phone)?.Format() ?? contact.Phone;
    }

    /// <summary>Trims an optional text.</summary>
    /// <param name="text">The text, possibly null.</param>
    /// <returns>The trimmed text, or null when nothing is left.</returns>
    private static string? NullWhenBlank(string? text)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
