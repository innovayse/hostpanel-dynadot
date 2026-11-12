using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>One transfer order Dynadot lists for a domain.</summary>
/// <param name="OrderId">The order id, digits only, so it can be put in an address.</param>
/// <param name="State">What the status word of the order means.</param>
internal sealed record DynadotTransferOrder(string OrderId, DynadotTransferState State);
