using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// The four contacts of a domain, one per role, each normalized. A role without a contact of its own holds the
/// registrant.
/// </summary>
/// <param name="Registrant">The registrant contact. Personal data: printed masked.</param>
/// <param name="Admin">The administrative contact. Personal data: printed masked.</param>
/// <param name="Technical">The technical contact. Personal data: printed masked.</param>
/// <param name="Billing">The billing contact. Personal data: printed masked.</param>
internal sealed record DynadotRoleContacts(
    RegistrarContact Registrant,
    RegistrarContact Admin,
    RegistrarContact Technical,
    RegistrarContact Billing);
