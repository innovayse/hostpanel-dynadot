using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;

/// <summary>
/// Dynadot's RESTful API over the host's transport. It builds each call from the plugin's own types, sends it through
/// <see cref="DynadotHttp"/> and turns the answer into a reply: a refusal Dynadot gives is a failure in the reply, and
/// an answer the plugin cannot trust throws. A registration, a renewal and a contact count only when Dynadot confirms
/// them with the member that proves the work. Logs carry the operation name, the HTTP status and the request id only:
/// the address, the sentence of the error and the body can echo a domain or a contact.
/// </summary>
internal sealed class DynadotApiClient : IDynadotApi
{
    /// <summary>Sends the calls.</summary>
    private readonly DynadotHttp _http;

    /// <summary>Where a refusal is recorded.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="DynadotApiClient"/> class.</summary>
    /// <param name="http">Sends the calls.</param>
    /// <param name="logger">Where a refusal is recorded.</param>
    public DynadotApiClient(DynadotHttp http, ILogger logger)
    {
        _http = http;
        _logger = logger;
    }

    /// <inheritdoc/>
    public Task<DynadotReply<DynadotDomainInfo>> GetDomainAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.GetDomain,
            HttpMethod.Get,
            DynadotPaths.Domain(domain.Name),
            domain.Name,
            true);
        return QueryAsync(
            connection,
            call,
            (reply) => DynadotDomainReader.Read(domain, DynadotAnswers.Data<DynadotDomainDataWire>(call, reply))
                ?? throw DynadotAnswers.Unexpected(call, reply),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<RegistrarAvailability>> CheckAvailabilityAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.CheckAvailability,
            HttpMethod.Get,
            DynadotPaths.DomainResource(domain.Name, DynadotResources.Search),
            domain.Name,
            false);
        return QueryAsync(connection, call, reply => ReadAvailability(call, reply), ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<DynadotExpiry>> RegisterAsync(
        DynadotConnection connection,
        DynadotPurchase purchase,
        CancellationToken ct)
    {
        var contact = DynadotContactMapper.ToWire(purchase.Contact);
        var body = new DynadotOrderBodyWire(new DynadotOrderWire(
            purchase.Years,
            null,
            contact,
            contact,
            contact,
            contact,
            purchase.Nameservers.Count == 0 ? null : purchase.Nameservers,
            DynadotWords.Word(purchase.Privacy ? DynadotPrivacy.Full : DynadotPrivacy.Off)));
        var call = new DynadotCall(
            DynadotOperations.Register,
            HttpMethod.Post,
            DynadotPaths.DomainResource(purchase.Domain.Name, DynadotResources.Register),
            purchase.Domain.Name,
            true,
            DynadotJson.Write(body));
        return QueryAsync(connection, call, reply => ReadExpiry(call, reply), ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<DynadotExpiry>> RenewAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        int years,
        int expiryYear,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.Renew,
            HttpMethod.Post,
            DynadotPaths.DomainResource(domain.Name, DynadotResources.Renew),
            domain.Name,
            true,
            DynadotJson.Write(new DynadotRenewBodyWire(years, expiryYear)));
        return QueryAsync(connection, call, reply => ReadExpiry(call, reply), ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> TransferInAsync(
        DynadotConnection connection,
        DynadotTransfer transfer,
        CancellationToken ct)
    {
        var contact = DynadotContactMapper.ToWire(transfer.Contact);
        var body = new DynadotOrderBodyWire(new DynadotOrderWire(
            DynadotLimits.TransferYears,
            transfer.EppCode,
            contact,
            contact,
            contact,
            contact,
            null,
            DynadotWords.Word(transfer.Privacy ? DynadotPrivacy.Full : DynadotPrivacy.Off)));
        var call = new DynadotCall(
            DynadotOperations.TransferIn,
            HttpMethod.Post,
            DynadotPaths.DomainResource(transfer.Domain.Name, DynadotResources.TransferIn),
            transfer.Domain.Name,
            true,
            DynadotJson.Write(body));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<IReadOnlyList<DynadotTransferOrder>>> GetTransfersAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.GetTransfers,
            HttpMethod.Get,
            DynadotPaths.TransferStatus(domain.Name),
            domain.Name,
            false);
        return QueryAsync(connection, call, reply => ReadTransfers(call, reply), ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> CancelTransferAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotTransferOrder order,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.CancelTransfer,
            HttpMethod.Post,
            DynadotPaths.Order(order.OrderId, DynadotResources.CancelTransfer),
            domain.Name,
            true,
            DynadotJson.Write(new DynadotCancelBodyWire(domain.Name)));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<RegistrarEppCode>> GetAuthCodeAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.GetAuthCode,
            HttpMethod.Get,
            DynadotPaths.DomainResource(domain.Name, DynadotResources.AuthCode),
            domain.Name,
            true);
        return QueryAsync(
            connection,
            call,
            reply => DynadotAnswers.Data<DynadotAuthCodeWire>(call, reply).AuthCode?.Trim() is { Length: > 0 } code
                ? new RegistrarEppCode(code)
                : throw DynadotAnswers.Unexpected(call, reply),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> SetNameserversAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        IReadOnlyList<string> nameservers,
        CancellationToken ct)
    {
        var body = new DynadotNameserversBodyWire(nameservers);
        return ChangeAsync(
            connection,
            Put(DynadotOperations.SetNameservers, domain, DynadotResources.Nameservers, body),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> SetRenewOptionAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotRenewOption option,
        CancellationToken ct)
    {
        var body = new DynadotRenewOptionBodyWire(DynadotWords.Word(option));
        var call = Put(DynadotOperations.SetRenewOption, domain, DynadotResources.RenewOption, body);
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> SetPrivacyAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotPrivacy privacy,
        CancellationToken ct)
    {
        var body = new DynadotPrivacyBodyWire(DynadotWords.Word(privacy));
        return ChangeAsync(connection, Put(DynadotOperations.SetPrivacy, domain, DynadotResources.Privacy, body), ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> SetLockAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        bool locked,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            Put(DynadotOperations.SetLock, domain, DynadotResources.Lock, new DynadotLockBodyWire(locked)),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<RegistrarContact>> GetContactAsync(
        DynadotConnection connection,
        DynadotContactId contactId,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.GetContact,
            HttpMethod.Get,
            DynadotPaths.Contact(contactId.Id),
            null,
            true);
        return QueryAsync(
            connection,
            call,
            reply => DynadotAnswers.Data<DynadotContactDataWire>(call, reply).Contact is { } wire
                ? DynadotContactMapper.FromWire(wire) ?? throw DynadotAnswers.Unexpected(call, reply)
                : throw DynadotAnswers.Unexpected(call, reply),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply<DynadotContactId>> CreateContactAsync(
        DynadotConnection connection,
        RegistrarContact contact,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.CreateContact,
            HttpMethod.Post,
            DynadotPaths.Contacts,
            null,
            true,
            DynadotJson.Write(new DynadotContactBodyWire(DynadotContactMapper.ToWire(contact))));
        return QueryAsync(
            connection,
            call,
            reply => DynadotAnswers.Data<DynadotContactIdWire>(call, reply).ContactId is int id and > 0
                ? new DynadotContactId(id)
                : throw DynadotAnswers.Unexpected(call, reply),
            ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> SetContactsAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotContactId contactId,
        CancellationToken ct)
    {
        var body = new DynadotDomainContactsBodyWire(contactId.Id, contactId.Id, contactId.Id, contactId.Id);
        var call = Put(DynadotOperations.SetContacts, domain, DynadotResources.DomainContacts, body);
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> AddRecordAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        RegistrarDnsRecord record,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.AddRecord,
            HttpMethod.Post,
            DynadotPaths.DomainResource(domain.Name, DynadotResources.Records),
            domain.Name,
            true,
            DynadotJson.Write(DynadotRecordMapper.ToBody(record, true)));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> RemoveRecordAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        RegistrarDnsRecord record,
        CancellationToken ct)
    {
        var call = new DynadotCall(
            DynadotOperations.RemoveRecord,
            HttpMethod.Delete,
            DynadotPaths.DomainResource(domain.Name, DynadotResources.Records),
            domain.Name,
            true,
            DynadotJson.Write(DynadotRecordMapper.ToBody(record, null)));
        return ChangeAsync(connection, call, ct);
    }

    /// <inheritdoc/>
    public Task<DynadotReply> GetAccountAsync(DynadotConnection connection, CancellationToken ct)
    {
        var call = new DynadotCall(DynadotOperations.GetAccount, HttpMethod.Get, DynadotPaths.Account, null, true);
        return ChangeAsync(connection, call, ct);
    }

    /// <summary>Builds a call that replaces a setting of a domain.</summary>
    /// <typeparam name="TBody">The wire type of the body.</typeparam>
    /// <param name="operation">The name of the operation.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="resource">The resource of the setting.</param>
    /// <param name="body">The body.</param>
    /// <returns>The signed call.</returns>
    private static DynadotCall Put<TBody>(string operation, DynadotDomainName domain, string resource, TBody body)
    {
        return new DynadotCall(
            operation,
            HttpMethod.Put,
            DynadotPaths.DomainResource(domain.Name, resource),
            domain.Name,
            true,
            DynadotJson.Write(body));
    }

    /// <summary>Reads the answer to a search.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>Available only when Dynadot says so and the name is not a premium name.</returns>
    /// <exception cref="DynadotApiException">The answer holds no flag or premium word the plugin can read.</exception>
    private static RegistrarAvailability ReadAvailability(DynadotCall call, DynadotHttpReply reply)
    {
        var wire = DynadotAnswers.Data<DynadotAvailabilityWire>(call, reply);
        if (!DynadotWireValues.TryFlag(wire.Available, out var available) || available is null)
        {
            throw DynadotAnswers.Unexpected(call, reply);
        }

        // A premium name is sold at a price the plugin does not ask for (register_premium is never sent).
        return wire.Premium is { } word && DynadotWords.IsPremium(word) is { } premium
            ? new RegistrarAvailability(available.Value && !premium)
            : throw DynadotAnswers.Unexpected(call, reply);
    }

    /// <summary>Reads the expiry of the answer to a registration or a renewal.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The expiry.</returns>
    /// <exception cref="DynadotApiException">The answer holds no expiry: the work is not proved.</exception>
    private static DynadotExpiry ReadExpiry(DynadotCall call, DynadotHttpReply reply)
    {
        var wire = DynadotAnswers.Data<DynadotExpiryWire>(call, reply);
        return DynadotWireValues.TryTimestamp(wire.ExpirationDate, out var expiresAt) && expiresAt is { } moment
            ? new DynadotExpiry(moment)
            : throw DynadotAnswers.Unexpected(call, reply);
    }

    /// <summary>Reads the transfer orders of a domain.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The orders.</returns>
    /// <exception cref="DynadotApiException">An order has no usable id or a status word not documented.</exception>
    private static IReadOnlyList<DynadotTransferOrder> ReadTransfers(DynadotCall call, DynadotHttpReply reply)
    {
        var orders = new List<DynadotTransferOrder>();
        foreach (var item in DynadotAnswers.Data<DynadotTransferDataWire>(call, reply).DomainTransferStatusList ?? [])
        {
            if (item is null
                || DynadotWireValues.OrderId(item.OrderId) is not { } id
                || item.TransferStatus is null
                || DynadotWords.TransferState(item.TransferStatus) is not { } state)
            {
                throw DynadotAnswers.Unexpected(call, reply);
            }

            orders.Add(new DynadotTransferOrder(id, state));
        }

        return orders;
    }

    /// <summary>Runs a call that reads something.</summary>
    /// <typeparam name="T">What the call reads.</typeparam>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <param name="read">Reads the value out of a successful answer; it throws for an answer it cannot trust.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The value, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot did not give a usable answer.</exception>
    private async Task<DynadotReply<T>> QueryAsync<T>(
        DynadotConnection connection,
        DynadotCall call,
        Func<DynadotHttpReply, T> read,
        CancellationToken ct)
        where T : class
    {
        var reply = await _http.SendAsync(connection, call, ct);
        return reply.IsSuccess
            ? DynadotReply<T>.Answered(read(reply))
            : DynadotReply<T>.Refused(FailureOf(call, reply));
    }

    /// <summary>Runs a call that changes something and answers nothing else.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot did not give a usable answer.</exception>
    private async Task<DynadotReply> ChangeAsync(DynadotConnection connection, DynadotCall call, CancellationToken ct)
    {
        var reply = await _http.SendAsync(connection, call, ct);
        if (!reply.IsSuccess)
        {
            return DynadotReply.Refused(FailureOf(call, reply));
        }

        DynadotAnswers.Confirm(call, reply);
        return DynadotReply.Accepted;
    }

    /// <summary>Decides why Dynadot refused a call, and records the refusal.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The failure.</returns>
    /// <exception cref="DynadotApiException">The refusal is not one the plugin can act on.</exception>
    private DynadotFailure FailureOf(DynadotCall call, DynadotHttpReply reply)
    {
        var error = DynadotErrorReader.Read(reply.Status, reply.Body);
        if (DynadotFailures.IsBusy(error))
        {
            throw DynadotAnswers.Busy(call, reply);
        }

        var failure = DynadotFailures.Classify(error, call.Subject)
            ?? throw DynadotAnswers.Unexpected(call, reply);
        _logger.LogInformation(
            "Dynadot refused {Operation} with HTTP {Status} as {Failure} (request {RequestId}).",
            call.Operation,
            (int)reply.Status,
            failure,
            reply.RequestId);
        return failure;
    }
}
