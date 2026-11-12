namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>A record of a sub host of a zone, as Dynadot lists and takes it.</summary>
/// <param name="SubHost">The sub host the record belongs to, relative to the zone.</param>
/// <param name="RecordType">The word of the record type.</param>
/// <param name="RecordValue1">The value; for a mail exchanger the host.</param>
/// <param name="RecordValue2">The second value; for a mail exchanger the priority.</param>
internal sealed record DynadotSubRecordWire(
    string? SubHost,
    string? RecordType,
    string? RecordValue1,
    string? RecordValue2);
