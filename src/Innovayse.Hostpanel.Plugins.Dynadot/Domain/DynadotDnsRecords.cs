using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// The rules about DNS records in one place: which records the plugin can write and when two records are the same.
/// Dynadot gives no id to a single record and keeps one time to live for the whole zone, so a record is found by its
/// type, name and value, and the time to live of a single record is neither written nor compared.
/// </summary>
internal static class DynadotDnsRecords
{
    /// <summary>
    /// Tells whether the plugin can write records of a type. A service record needs a weight and a port in one value,
    /// which the contract has no members for.
    /// </summary>
    /// <param name="type">The record type.</param>
    /// <returns>True for A, AAAA, CNAME, MX, TXT and NS.</returns>
    public static bool IsSupported(RegistrarDnsRecordType type)
    {
        return type is RegistrarDnsRecordType.A
            or RegistrarDnsRecordType.Aaaa
            or RegistrarDnsRecordType.Cname
            or RegistrarDnsRecordType.Mx
            or RegistrarDnsRecordType.Txt
            or RegistrarDnsRecordType.Ns;
    }

    /// <summary>Tells whether a record is one the plugin can send.</summary>
    /// <param name="record">The record.</param>
    /// <returns>
    /// True for a supported type, a valid name, a value, a time to live of zero or more and, for a mail exchanger, a
    /// priority. A delegation record is refused at the apex, where Dynadot does not accept it.
    /// </returns>
    public static bool IsAcceptable(RegistrarDnsRecord record)
    {
        return IsSupported(record.Type)
            && DynadotHostName.IsRecordName(record.Host)
            && !string.IsNullOrWhiteSpace(record.Value)
            && record.Ttl >= 0
            && (record.Type != RegistrarDnsRecordType.Ns || record.Host != DynadotHostName.Apex)
            && (record.Type != RegistrarDnsRecordType.Mx || record.Priority is >= 0 and <= DynadotLimits.MaxPriority);
    }

    /// <summary>
    /// Tells whether two records are the same record: the same type, name, value and, for a mail exchanger, priority.
    /// </summary>
    /// <param name="first">The first record.</param>
    /// <param name="second">The second record.</param>
    /// <returns>
    /// True when type and name agree, the name ignoring case, and the value agrees. A text record is compared exactly;
    /// the other values ignore case and a trailing dot. The time to live is not compared.
    /// </returns>
    public static bool Same(RegistrarDnsRecord first, RegistrarDnsRecord second)
    {
        if (first.Type != second.Type || !string.Equals(first.Host, second.Host, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (first.Type == RegistrarDnsRecordType.Mx && first.Priority != second.Priority)
        {
            return false;
        }

        return first.Type == RegistrarDnsRecordType.Txt
            ? string.Equals(first.Value, second.Value, StringComparison.Ordinal)
            : string.Equals(Plain(first.Value), Plain(second.Value), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Tells whether a zone holds a record.</summary>
    /// <param name="zone">The records of the zone.</param>
    /// <param name="record">The record to look for.</param>
    /// <returns>True when the zone holds the same record.</returns>
    public static bool Holds(IEnumerable<RegistrarDnsRecord> zone, RegistrarDnsRecord record)
    {
        return zone.Any(held => Same(held, record));
    }

    /// <summary>Puts a record value in the form two values are compared in.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value without surrounding white space or a trailing dot.</returns>
    private static string Plain(string value)
    {
        return value.Trim().TrimEnd('.');
    }
}
