using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a search for a domain name.</summary>
/// <param name="DomainName">The name the answer is about.</param>
/// <param name="Available">
/// Whether the name can be registered. The documentation types it as a boolean and its example shows a word, so it is
/// kept as it came and decided in <c>DynadotWireValues</c>.
/// </param>
/// <param name="Premium">Whether the name is a premium name: yes, no or unknown.</param>
internal sealed record DynadotAvailabilityWire(string? DomainName, JsonElement? Available, string? Premium);
