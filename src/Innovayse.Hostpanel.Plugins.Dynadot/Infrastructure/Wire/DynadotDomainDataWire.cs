namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a read of one domain.</summary>
/// <param name="DomainInfo">What Dynadot holds for the domain.</param>
internal sealed record DynadotDomainDataWire(DynadotDomainInfoWire? DomainInfo);
