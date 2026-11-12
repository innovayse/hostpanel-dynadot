using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a registration or a renewal.</summary>
/// <param name="ExpirationDate">
/// When the registration now ends, in milliseconds since 1970. The examples show a number and a text, so it is kept as
/// it came and decided in <c>DynadotWireValues</c>.
/// </param>
internal sealed record DynadotExpiryWire(JsonElement? ExpirationDate);
