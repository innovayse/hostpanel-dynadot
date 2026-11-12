namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that creates a contact.</summary>
/// <param name="Contact">The contact to create. Personal data.</param>
internal sealed record DynadotContactBodyWire(DynadotContactWire Contact);
