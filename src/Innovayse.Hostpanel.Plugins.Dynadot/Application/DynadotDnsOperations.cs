using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The DNS operations of a domain whose zone Dynadot hosts. Dynadot adds records to the zone as it is and removes the
/// records it is given, without an id for a single record. Each change therefore reads the zone first, finds the record
/// by type, name and value, and sends only what is missing, so a repeat finds the work done. A domain that uses other
/// nameservers has no zone at Dynadot: its records are not listed, and a change is refused rather than silently moving
/// the domain to Dynadot's servers.
/// </summary>
internal sealed class DynadotDnsOperations
{
    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly DynadotDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="DynadotDnsOperations"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public DynadotDnsOperations(IDynadotApi api, DynadotDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Reads the records of the zone that the plugin can represent.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, none for a domain whose zone is not at Dynadot, <c>NotFound</c> or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        return loaded.Failure is { } failure
            ? DynadotOutcomes.ValueFailure<IReadOnlyList<RegistrarDnsRecord>>(failure)
            : ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>.Done(loaded.Value.Records);
    }

    /// <summary>Adds a record, unless the zone already holds it.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        if (!DynadotDnsRecords.IsAcceptable(context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Refusal is { } refusal)
        {
            return refusal;
        }

        if (DynadotDnsRecords.Holds(zone.Loaded.Value.Records, context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return Answer(await _api.AddRecordAsync(zone.Loaded.Connection, zone.Loaded.Name, context.Record, ct));
    }

    /// <summary>
    /// Changes a record, unless the zone already shows the change. The new record is added first, so a failure between
    /// the two calls never loses the record, and a repeat finds the new one and only removes the old one. The time to
    /// live belongs to the whole zone and is never written, so a change of the time to live alone is refused.
    /// </summary>
    /// <param name="context">The account, the domain, the record as it is now and the content it should have.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when nothing differs, <c>NotFound</c> or a refusal, among them a change
    /// of the time to live alone.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        if (!DynadotDnsRecords.IsAcceptable(context.Current) || !DynadotDnsRecords.IsAcceptable(context.Updated))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Refusal is { } refusal)
        {
            return refusal;
        }

        var records = zone.Loaded.Value.Records;
        var hasCurrent = DynadotDnsRecords.Holds(records, context.Current);
        var hasUpdated = DynadotDnsRecords.Holds(records, context.Updated);
        if (!hasCurrent)
        {
            return hasUpdated
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (DynadotDnsRecords.Same(context.Current, context.Updated))
        {
            // The time to live belongs to the whole zone and is never written, so a different one cannot be applied.
            return context.Current.Ttl == context.Updated.Ttl
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        if (!hasUpdated)
        {
            var added = await _api.AddRecordAsync(zone.Loaded.Connection, zone.Loaded.Name, context.Updated, ct);
            if (added.Failure is not null)
            {
                return Answer(added);
            }
        }

        return Answer(await _api.RemoveRecordAsync(zone.Loaded.Connection, zone.Loaded.Name, context.Current, ct));
    }

    /// <summary>Removes a record, unless it is already gone.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a record that is gone, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        if (!DynadotDnsRecords.IsAcceptable(context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var zone = await LoadZoneAsync(context.Connection, context.Domain, ct);
        if (zone.Refusal is { } refusal)
        {
            return refusal;
        }

        if (!DynadotDnsRecords.Holds(zone.Loaded.Value.Records, context.Record))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return Answer(await _api.RemoveRecordAsync(zone.Loaded.Connection, zone.Loaded.Name, context.Record, ct));
    }

    /// <summary>Reads the domain for a change of its zone and refuses a zone that is not at Dynadot.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="domain">The domain the host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or the outcome that ends the operation.</returns>
    private async Task<DynadotZone> LoadZoneAsync(
        RegistrarConnection connection,
        RegistrarDomain domain,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(connection, domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotZone.Ended(DynadotOutcomes.ActionFailure(failure));
        }

        return loaded.Value.ZoneHosted
            ? DynadotZone.Open(loaded)
            : DynadotZone.Ended(
                OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid));
    }

    /// <summary>Answers a change from the reply of Dynadot.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns><c>Succeeded</c> or the refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Answer(DynadotReply reply)
    {
        return reply.Failure is { } failure
            ? DynadotOutcomes.ActionFailure(failure)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
