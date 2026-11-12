namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to the creation of a contact.</summary>
/// <param name="ContactId">The id Dynadot gave to the contact.</param>
internal sealed record DynadotContactIdWire(int? ContactId);
