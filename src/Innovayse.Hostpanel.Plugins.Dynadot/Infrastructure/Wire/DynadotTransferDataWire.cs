namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a read of the transfer orders of a domain.</summary>
/// <param name="DomainTransferStatusList">The orders.</param>
internal sealed record DynadotTransferDataWire(IReadOnlyList<DynadotTransferItemWire?>? DomainTransferStatusList);
