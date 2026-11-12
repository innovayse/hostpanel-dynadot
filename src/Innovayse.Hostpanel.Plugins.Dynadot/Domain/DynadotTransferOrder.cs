using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>One transfer order Dynadot lists for a domain.</summary>
/// <param name="OrderId">The order id, digits only, so it can be put in an address.</param>
/// <param name="State">What the status word of the order means.</param>
internal sealed record DynadotTransferOrder(string OrderId, DynadotTransferState State)
{
    /// <summary>
    /// Gets a value indicating whether the order is being worked on or is done without the domain showing in the
    /// account yet, so ordering the transfer again would buy it twice. Every operation that asks whether a transfer is
    /// under way uses this one rule.
    /// </summary>
    public bool IsUnderWay => State is DynadotTransferState.Pending or DynadotTransferState.Transferred;
}
