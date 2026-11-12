namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that replaces the nameservers of a domain.</summary>
/// <param name="NameserverList">The complete list of host names.</param>
internal sealed record DynadotNameserversBodyWire(IReadOnlyList<string> NameserverList);
