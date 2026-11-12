using System.Globalization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>The one mapping between the DNS records of the SDK and the records Dynadot takes and gives.</summary>
internal static class DynadotRecordMapper
{
    /// <summary>Builds the body that adds or removes one record.</summary>
    /// <param name="record">The record, checked.</param>
    /// <param name="addToCurrent">True to add to the zone as it is, null for a removal.</param>
    /// <returns>The body: an apex record goes in the main list, any other record in the sub list.</returns>
    public static DynadotRecordsBodyWire ToBody(RegistrarDnsRecord record, bool? addToCurrent)
    {
        var word = DynadotWords.Word(record.Type);
        var second = record.Type == RegistrarDnsRecordType.Mx
            ? record.Priority?.ToString(CultureInfo.InvariantCulture)
            : null;
        return record.Host == DynadotHostName.Apex
            ? new DynadotRecordsBodyWire([new DynadotMainRecordWire(word, record.Value, second)], null, addToCurrent)
            : new DynadotRecordsBodyWire(
                null,
                [new DynadotSubRecordWire(record.Host, word, record.Value, second)],
                addToCurrent);
    }

    /// <summary>Reads a record of the apex.</summary>
    /// <param name="wire">The wire record.</param>
    /// <param name="ttl">The time to live of the zone.</param>
    /// <param name="valid">False when the record has a type the plugin represents but an unreadable value.</param>
    /// <returns>The record, or null for a type the plugin cannot represent or an unreadable value.</returns>
    public static RegistrarDnsRecord? FromMain(DynadotMainRecordWire wire, int ttl, out bool valid)
    {
        return Read(DynadotHostName.Apex, wire.RecordType, wire.RecordValue1, wire.RecordValue2, ttl, out valid);
    }

    /// <summary>Reads a record of a sub host.</summary>
    /// <param name="wire">The wire record.</param>
    /// <param name="ttl">The time to live of the zone.</param>
    /// <param name="valid">False when the record has a type the plugin represents but an unreadable value.</param>
    /// <returns>The record, or null for a type the plugin cannot represent or an unreadable value.</returns>
    public static RegistrarDnsRecord? FromSub(DynadotSubRecordWire wire, int ttl, out bool valid)
    {
        if (string.IsNullOrWhiteSpace(wire.SubHost))
        {
            valid = false;
            return null;
        }

        return Read(wire.SubHost.Trim(), wire.RecordType, wire.RecordValue1, wire.RecordValue2, ttl, out valid);
    }

    /// <summary>Reads one record.</summary>
    /// <param name="host">The host name relative to the zone.</param>
    /// <param name="typeWord">The word of the type.</param>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <param name="ttl">The time to live of the zone.</param>
    /// <param name="valid">False when the record has a type the plugin represents but a value it cannot read.</param>
    /// <returns>The record, or null.</returns>
    private static RegistrarDnsRecord? Read(
        string host,
        string? typeWord,
        string? value1,
        string? value2,
        int ttl,
        out bool valid)
    {
        valid = true;
        if (typeWord is null || DynadotWords.RecordType(typeWord) is not { } type)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(value1))
        {
            valid = false;
            return null;
        }

        int? priority = null;
        if (type == RegistrarDnsRecordType.Mx)
        {
            if (!int.TryParse(value2, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            {
                valid = false;
                return null;
            }

            priority = parsed;
        }

        return new RegistrarDnsRecord(null, type, host, value1.Trim(), ttl, priority);
    }
}
