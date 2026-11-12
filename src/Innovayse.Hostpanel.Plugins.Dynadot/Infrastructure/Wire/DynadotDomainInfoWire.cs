using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>What Dynadot holds for one domain of the account, with the members the plugin reads.</summary>
/// <param name="DomainName">The domain name.</param>
/// <param name="ExpirationDate">
/// When the registration ends, in milliseconds since 1970. The examples show a number and a text, so it is kept as it
/// came and decided in <c>DynadotWireValues</c>.
/// </param>
/// <param name="GlueInfo">The nameserver and zone settings.</param>
/// <param name="RegistrantContactId">The id of the registrant contact.</param>
/// <param name="Locked">Whether the registrar lock is on; the example shows a word, so it is kept as it came.</param>
/// <param name="Privacy">The WHOIS privacy level.</param>
/// <param name="RenewOption">The renewal setting.</param>
/// <param name="Status">The status word of the domain.</param>
internal sealed record DynadotDomainInfoWire(
    string? DomainName,
    JsonElement? ExpirationDate,
    DynadotGlueWire? GlueInfo,
    int? RegistrantContactId,
    JsonElement? Locked,
    string? Privacy,
    string? RenewOption,
    string? Status);
