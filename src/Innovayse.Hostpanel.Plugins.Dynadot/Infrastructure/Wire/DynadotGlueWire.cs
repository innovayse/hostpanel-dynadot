using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The nameserver and zone settings of a domain.</summary>
/// <param name="GlueType">The word that says who serves the zone; <c>dns</c> means Dynadot's own servers.</param>
/// <param name="NameserverList">The nameservers the domain delegates to.</param>
/// <param name="DnsMainList">The records of the apex of Dynadot's zone.</param>
/// <param name="DnsSubList">The records of the sub hosts of Dynadot's zone.</param>
/// <param name="Ttl">The one time to live of the zone, a number or a text of digits.</param>
internal sealed record DynadotGlueWire(
    string? GlueType,
    IReadOnlyList<DynadotNameserverWire?>? NameserverList,
    IReadOnlyList<DynadotMainRecordWire?>? DnsMainList,
    IReadOnlyList<DynadotSubRecordWire?>? DnsSubList,
    JsonElement? Ttl);
