using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The operations that change or read the settings of a domain the account holds: nameservers, the switches and the
/// contact. Each one reads the domain first, so a state that is already as wanted is answered as already applied and
/// nothing is sent.
/// </summary>
internal sealed class DynadotSettingsOperations
{
    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly DynadotDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="DynadotSettingsOperations"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public DynadotSettingsOperations(IDynadotApi api, DynadotDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Replaces the nameservers of a domain.</summary>
    /// <param name="context">The account, the domain and the complete list.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> for the same servers, <c>NotFound</c> or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        if (DynadotHostName.NormalizeServers(context.Nameservers) is not { Count: > 0 } wanted)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.NameserverInvalid);
        }

        if (DynadotHostName.SameServers(loaded.Value.Nameservers, wanted))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetNameserversAsync(loaded.Connection, loaded.Name, wanted, ct);
        return Answer(reply, RegistrarRefusalReason.NameserverInvalid);
    }

    /// <summary>Switches the automatic renewal of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal. A
    /// domain that follows the account default is not taken for either state.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var wanted = context.Enabled ? DynadotRenewOption.Auto : DynadotRenewOption.DoNot;
        if (loaded.Value.RenewOption == wanted)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetRenewOptionAsync(loaded.Connection, loaded.Name, wanted, ct);
        return Answer(reply, RegistrarRefusalReason.Other);
    }

    /// <summary>Switches the WHOIS privacy of a domain on (full) or off.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal.
    /// A domain with partial privacy is neither on nor off, so either wish changes it.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var wanted = context.Enabled ? DynadotPrivacy.Full : DynadotPrivacy.Off;
        if (loaded.Value.Privacy == wanted)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetPrivacyAsync(loaded.Connection, loaded.Name, wanted, ct);
        return Answer(reply, RegistrarRefusalReason.Other);
    }

    /// <summary>Switches the registrar lock of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> for a domain already in the state, <c>NotFound</c> or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        if (loaded.Value.Locked == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var reply = await _api.SetLockAsync(loaded.Connection, loaded.Name, context.Enabled, ct);
        return Answer(reply, RegistrarRefusalReason.Other);
    }

    /// <summary>Reads the registrant contact of a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, <c>NotFound</c> when there is no domain or no contact, or a refusal.</returns>
    public async Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ValueFailure<RegistrarContact>(failure, RegistrarRefusalReason.Other);
        }

        var registrantId = loaded.Value.RegistrantContactId ?? 0;
        if (registrantId <= 0)
        {
            return ValueResult<RegistrarContact, RegistrarRefusalReason>.NotFound();
        }

        var reply = await _api.GetContactAsync(
            loaded.Connection,
            new DynadotContactId(registrantId),
            ct);
        return reply.Failure is { } refusal
            ? DynadotOutcomes.ValueFailure<RegistrarContact>(refusal, RegistrarRefusalReason.Other)
            : ValueResult<RegistrarContact, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>
    /// Replaces the contacts of a domain with one contact in every role, as at registration. The contact is created in
    /// the account first and then assigned, because the contacts of an account can be shared by several domains.
    /// </summary>
    /// <param name="context">The account, the domain and the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c> when the registrant already is this contact, <c>NotFound</c> or a
    /// refusal of Dynadot.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        if (!DynadotContacts.IsComplete(context.Contact))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } failure)
        {
            return DynadotOutcomes.ActionFailure(failure, RegistrarRefusalReason.ContactInvalid);
        }

        var wanted = DynadotContacts.Normalize(context.Contact);
        if (loaded.Value.RegistrantContactId is int heldId and > 0)
        {
            var held = await _api.GetContactAsync(loaded.Connection, new DynadotContactId(heldId), ct);
            if (held.Failure is null && DynadotContacts.Same(wanted, held.Value))
            {
                return OperationResult<RegistrarRefusalReason>.AlreadyDone();
            }
        }

        var created = await _api.CreateContactAsync(loaded.Connection, wanted, ct);
        if (created.Failure is { } createFailure)
        {
            return DynadotOutcomes.ActionFailure(createFailure, RegistrarRefusalReason.ContactInvalid);
        }

        var reply = await _api.SetContactsAsync(loaded.Connection, loaded.Name, created.Value, ct);
        return Answer(reply, RegistrarRefusalReason.ContactInvalid);
    }

    /// <summary>Answers a change from the reply of Dynadot.</summary>
    /// <param name="reply">The reply.</param>
    /// <param name="whenInvalid">What a rejected request means for the operation.</param>
    /// <returns><c>Succeeded</c> or the refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Answer(
        DynadotReply reply,
        RegistrarRefusalReason whenInvalid)
    {
        return reply.Failure is { } failure
            ? DynadotOutcomes.ActionFailure(failure, whenInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
