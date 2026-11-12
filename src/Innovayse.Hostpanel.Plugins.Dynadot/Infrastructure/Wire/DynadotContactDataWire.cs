namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a read of a contact.</summary>
/// <param name="Contact">The contact. Personal data.</param>
internal sealed record DynadotContactDataWire(DynadotContactWire? Contact);
