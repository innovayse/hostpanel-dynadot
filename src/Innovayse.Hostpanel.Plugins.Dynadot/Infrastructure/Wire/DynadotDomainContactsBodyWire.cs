namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that assigns contacts to a domain; the documentation asks for all four.</summary>
/// <param name="RegistrantContactId">The id of the registrant contact.</param>
/// <param name="AdminContactId">The id of the administrative contact.</param>
/// <param name="TechnicalContactId">The id of the technical contact.</param>
/// <param name="BillingContactId">The id of the billing contact.</param>
internal sealed record DynadotDomainContactsBodyWire(
    int RegistrantContactId,
    int AdminContactId,
    int TechnicalContactId,
    int BillingContactId);
