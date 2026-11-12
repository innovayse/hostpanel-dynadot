using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>Reads what Dynadot holds for a domain into the plugin's own type.</summary>
internal static class DynadotDomainReader
{
    /// <summary>Reads the data of the answer to a read of one domain.</summary>
    /// <param name="domain">The domain that was asked for.</param>
    /// <param name="data">The data of the answer.</param>
    /// <returns>
    /// The domain, or null when the answer is not what the documentation says: it is about another domain, has no
    /// status, or holds a word, a number or a record the plugin cannot read.
    /// </returns>
    public static DynadotDomainInfo? Read(DynadotDomainName domain, DynadotDomainDataWire data)
    {
        if (data.DomainInfo is not { } wire
            || (wire.DomainName is not null
                && !string.Equals(wire.DomainName.Trim(), domain.Name, StringComparison.OrdinalIgnoreCase))
            || wire.Status is null
            || DynadotWords.DomainStatus(wire.Status) is not { } status
            || !DynadotWireValues.TryTimestamp(wire.ExpirationDate, out var expiresAt)
            || !DynadotWireValues.TryFlag(wire.Locked, out var locked))
        {
            return null;
        }

        var renew = wire.RenewOption is null ? null : DynadotWords.RenewOption(wire.RenewOption);
        var privacy = wire.Privacy is null ? null : DynadotWords.Privacy(wire.Privacy);
        if ((wire.RenewOption is not null && renew is null) || (wire.Privacy is not null && privacy is null))
        {
            return null;
        }

        var glue = wire.GlueInfo;
        var hosted = string.Equals(glue?.GlueType, DynadotWords.HostedZone, StringComparison.OrdinalIgnoreCase);
        if (!ReadNameservers(glue, out var nameservers) || !ReadRecords(glue, hosted, out var records))
        {
            return null;
        }

        return new DynadotDomainInfo(
            domain,
            status,
            expiresAt,
            renew,
            privacy,
            locked,
            hosted,
            nameservers,
            records,
            wire.RegistrantContactId);
    }

    /// <summary>Reads the nameservers.</summary>
    /// <param name="glue">The glue settings, or null.</param>
    /// <param name="nameservers">The nameservers in lower case.</param>
    /// <returns>False when a nameserver is missing its name.</returns>
    private static bool ReadNameservers(DynadotGlueWire? glue, out IReadOnlyList<string> nameservers)
    {
        var names = new List<string>();
        nameservers = names;
        foreach (var server in glue?.NameserverList ?? [])
        {
            if (string.IsNullOrWhiteSpace(server?.ServerName))
            {
                return false;
            }

            names.Add(server.ServerName.Trim().TrimEnd('.').ToLowerInvariant());
        }

        return true;
    }

    /// <summary>Reads the records of the zone Dynadot hosts.</summary>
    /// <param name="glue">The glue settings, or null.</param>
    /// <param name="hosted">Whether Dynadot hosts the zone; otherwise the lists are ignored.</param>
    /// <param name="records">The records the plugin can represent.</param>
    /// <returns>False when a record has a type the plugin represents but a value it cannot read, or is empty.</returns>
    private static bool ReadRecords(DynadotGlueWire? glue, bool hosted, out IReadOnlyList<RegistrarDnsRecord> records)
    {
        var result = new List<RegistrarDnsRecord>();
        records = result;
        if (!hosted || glue is null || !DynadotWireValues.TryTtl(glue.Ttl, out var ttl))
        {
            return !hosted || glue is null;
        }

        foreach (var main in glue.DnsMainList ?? [])
        {
            if (main is null)
            {
                return false;
            }

            var record = DynadotRecordMapper.FromMain(main, ttl, out var valid);
            if (!valid)
            {
                return false;
            }

            AddIfRepresented(result, record);
        }

        foreach (var sub in glue.DnsSubList ?? [])
        {
            if (sub is null)
            {
                return false;
            }

            var record = DynadotRecordMapper.FromSub(sub, ttl, out var valid);
            if (!valid)
            {
                return false;
            }

            AddIfRepresented(result, record);
        }

        return true;
    }

    /// <summary>Adds a record to a list when the plugin can represent it.</summary>
    /// <param name="list">The list.</param>
    /// <param name="record">The record, or null for a type the plugin cannot represent.</param>
    private static void AddIfRepresented(List<RegistrarDnsRecord> list, RegistrarDnsRecord? record)
    {
        if (record is not null)
        {
            list.Add(record);
        }
    }
}
