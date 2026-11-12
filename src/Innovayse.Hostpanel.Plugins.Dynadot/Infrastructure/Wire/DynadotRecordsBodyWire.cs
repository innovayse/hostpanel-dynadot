namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the calls that add records to a zone and that remove records from it.</summary>
/// <param name="DnsMainList">The records of the apex, or null for none.</param>
/// <param name="DnsSubList">The records of the sub hosts, or null for none.</param>
/// <param name="AddDnsToCurrentSetting">
/// True to add the records to the zone as it is. The documentation says the default replaces the whole zone, so an add
/// always sends true; a removal sends null.
/// </param>
internal sealed record DynadotRecordsBodyWire(
    IReadOnlyList<DynadotMainRecordWire>? DnsMainList,
    IReadOnlyList<DynadotSubRecordWire>? DnsSubList,
    bool? AddDnsToCurrentSetting);
