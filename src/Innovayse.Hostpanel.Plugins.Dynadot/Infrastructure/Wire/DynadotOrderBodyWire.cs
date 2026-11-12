namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the calls that register a domain and that transfer one in.</summary>
/// <param name="Domain">The order. Personal data and, for a transfer, the authorization code.</param>
internal sealed record DynadotOrderBodyWire(DynadotOrderWire Domain);
