namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>One nameserver of a domain.</summary>
/// <param name="ServerName">The host name of the nameserver.</param>
internal sealed record DynadotNameserverWire(string? ServerName);
