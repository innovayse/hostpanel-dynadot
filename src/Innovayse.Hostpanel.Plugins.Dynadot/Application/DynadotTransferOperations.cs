using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The operations around a transfer: the incoming transfer itself, the check on an order that is still being worked on,
/// the cancellation, and the preparation of an outgoing transfer. A domain that has not arrived yet is not in the
/// account, so the orders are asked for after the domain.
/// </summary>
internal sealed class DynadotTransferOperations
{
    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly DynadotDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="DynadotTransferOperations"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public DynadotTransferOperations(IDynadotApi api, DynadotDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Starts an incoming transfer, unless the account holds the domain or has an order for it.</summary>
    /// <param name="context">The account, the name, the authorization code and the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, <c>AlreadyApplied</c> for a transfer under way or done, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(context.Connection) is not { } connection)
        {
            return DynadotOutcomes.Denied<RegistrarOrder>();
        }

        if (DynadotDomainName.TryParse(context.DomainName) is not { } domain)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (string.IsNullOrWhiteSpace(context.EppCode))
        {
            return Refused(RegistrarRefusalReason.EppCodeInvalid);
        }

        if (!DynadotContacts.IsComplete(context.Contact))
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var held = await _api.GetDomainAsync(connection, domain, ct);
        if (held.Failure is null)
        {
            return held.Value.Status == DynadotDomainStatus.Failed
                ? Refused(RegistrarRefusalReason.Other)
                : ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held.Value));
        }

        if (held.Failure != DynadotFailure.NotFound)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(held.Failure.Value, RegistrarRefusalReason.Other);
        }

        var orders = await ReadOrdersAsync(connection, domain, ct);
        if (orders.Failure is { } ordersFailure)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(ordersFailure, RegistrarRefusalReason.Other);
        }

        if (orders.Value.Any(order => order.State == DynadotTransferState.Pending))
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(Ordered(domain));
        }

        var transfer = new DynadotTransfer(
            domain,
            context.EppCode.Trim(),
            context.WhoisPrivacy,
            DynadotContacts.Normalize(context.Contact));
        var reply = await _api.TransferInAsync(connection, transfer, ct);
        return reply.Failure switch
        {
            null => ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(Ordered(domain)),
            DynadotFailure.StateConflict => Refused(RegistrarRefusalReason.TransferNotAllowed),
            { } failure => DynadotOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other),
        };
    }

    /// <summary>Asks whether a registration or a transfer Dynadot accepted is now active.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, still polling while the transfer is under way; <c>NotFound</c> when the account has neither the
    /// domain nor an order for it, or a refusal when the order failed.
    /// </returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is null)
        {
            return loaded.Value.Status == DynadotDomainStatus.Failed
                ? Refused(RegistrarRefusalReason.Other)
                : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(OrderOf(loaded.Value));
        }

        if (loaded.Failure != DynadotFailure.NotFound)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(loaded.Failure.Value, RegistrarRefusalReason.Other);
        }

        return await AnswerFromOrdersAsync(context, ct);
    }

    /// <summary>Cancels an incoming transfer that has not completed.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when no order is waiting any more, <c>NotFound</c> when there never was
    /// one, a refusal when the transfer is done, or a refusal of Dynadot.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(context.Connection) is not { } connection)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.AccessDenied);
        }

        if (DynadotDomainName.TryParse(context.Domain.Name) is not { } domain)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        var held = await _api.GetDomainAsync(connection, domain, ct);
        if (held.Failure is null)
        {
            // The domain is in the account, so the transfer is complete and there is nothing to cancel.
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TransferNotAllowed);
        }

        if (held.Failure != DynadotFailure.NotFound)
        {
            return DynadotOutcomes.ActionFailure(held.Failure.Value, RegistrarRefusalReason.Other);
        }

        var orders = await ReadOrdersAsync(connection, domain, ct);
        if (orders.Failure is { } ordersFailure)
        {
            return DynadotOutcomes.ActionFailure(ordersFailure, RegistrarRefusalReason.Other);
        }

        if (orders.Value.Count == 0)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        var pending = orders.Value.FirstOrDefault(order => order.State == DynadotTransferState.Pending);
        if (pending is null)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.CancelTransferAsync(connection, domain, pending, ct);
        return reply.Failure switch
        {
            null => OperationResult<RegistrarRefusalReason>.Done(),
            DynadotFailure.StateConflict => OperationResult<RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.TransferNotAllowed),
            { } failure => DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other),
        };
    }

    /// <summary>Prepares an outgoing transfer: unlocks the domain, so that its code can be read and used.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain that is not locked, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.Locked == false)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetLockAsync(loaded.Connection, loaded.Name, false, ct);
        return reply.Failure is { } refusal
            ? DynadotOutcomes.ActionFailure(refusal, RegistrarRefusalReason.Other)
            : OperationResult<RegistrarRefusalReason>.Done();
    }

    /// <summary>Reads the authorization code of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code, <c>NotFound</c>, or a refusal.</returns>
    public async Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ValueFailure<RegistrarEppCode>(failure, RegistrarRefusalReason.Other);
        }

        var reply = await _api.GetAuthCodeAsync(loaded.Connection, loaded.Name, ct);
        return reply.Failure is { } refusal
            ? DynadotOutcomes.ValueFailure<RegistrarEppCode>(refusal, RegistrarRefusalReason.TransferNotAllowed)
            : ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>Answers the check on an order from the orders Dynadot lists for a domain not yet held.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Still polling for a pending order, a refusal for a failed one, otherwise <c>NotFound</c>.</returns>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> AnswerFromOrdersAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(context.Connection) is not { } connection)
        {
            return DynadotOutcomes.Denied<RegistrarOrder>();
        }

        if (DynadotDomainName.TryParse(context.Domain.Name) is not { } domain)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.NotFound();
        }

        var orders = await ReadOrdersAsync(connection, domain, ct);
        if (orders.Failure is { } failure)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        // The orders of a domain include old ones, so the one that decides is the one still being worked on, then a
        // failed one; a transfer that finished without the domain showing yet is waited for like a pending one.
        if (orders.Value.Any(order => order.State is DynadotTransferState.Pending or DynadotTransferState.Transferred))
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(Ordered(domain));
        }

        return orders.Value.Count == 0
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.NotFound()
            : Refused(RegistrarRefusalReason.TransferNotAllowed);
    }

    /// <summary>Reads the incoming transfer orders of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The orders; none when Dynadot has none for the domain.</returns>
    private async Task<DynadotReply<IReadOnlyList<DynadotTransferOrder>>> ReadOrdersAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct)
    {
        var reply = await _api.GetTransfersAsync(connection, domain, ct);
        return reply.Failure == DynadotFailure.NotFound
            ? DynadotReply<IReadOnlyList<DynadotTransferOrder>>.Answered([])
            : reply;
    }

    /// <summary>Builds the order of a transfer Dynadot accepted. Whether it is complete is asked later.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The order, still polling, with the domain name as the reference.</returns>
    private static RegistrarOrder Ordered(DynadotDomainName domain)
    {
        return new RegistrarOrder(domain.Name, null, true);
    }

    /// <summary>Builds the order of a domain the account holds.</summary>
    /// <param name="info">What the account holds.</param>
    /// <returns>The order; the domain name is the reference.</returns>
    private static RegistrarOrder OrderOf(DynadotDomainInfo info)
    {
        return new RegistrarOrder(info.Name.Name, info.ExpiresAt, info.Status != DynadotDomainStatus.Active);
    }

    /// <summary>Builds a refusal.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }
}
