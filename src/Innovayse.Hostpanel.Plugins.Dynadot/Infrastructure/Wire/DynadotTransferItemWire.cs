using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>One transfer order of a domain.</summary>
/// <param name="OrderId">
/// The order id. The documentation types it as a text and its example shows a text of digits; a number is read too.
/// </param>
/// <param name="TransferStatus">The status word of the order.</param>
internal sealed record DynadotTransferItemWire(JsonElement? OrderId, string? TransferStatus);
