using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The operations that sell a domain for a period: availability, registration and renewal. Every one reads what the
/// account holds first, so a repeat after a lost answer never buys the same thing twice.
/// </summary>
internal sealed class DynadotOrderOperations
{
    /// <summary>The calls to Dynadot.</summary>
    private readonly IDynadotApi _api;

    /// <summary>Reads what the account holds before an operation changes it.</summary>
    private readonly DynadotDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="DynadotOrderOperations"/> class.</summary>
    /// <param name="api">The calls to Dynadot.</param>
    /// <param name="loader">Reads what the account holds before an operation changes it.</param>
    public DynadotOrderOperations(IDynadotApi api, DynadotDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Checks whether a domain name can be registered now.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability, or a refusal; a name that cannot be a domain is not available to register.</returns>
    public async Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        if (DynadotConnection.TryCreate(context.Connection) is not { } connection)
        {
            return DynadotOutcomes.Denied<RegistrarAvailability>();
        }

        if (DynadotDomainName.TryParse(context.DomainName) is not { } domain)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.DomainUnavailable);
        }

        var reply = await _api.CheckAvailabilityAsync(connection, domain, ct);
        return reply.Failure is { } failure
            ? DynadotOutcomes.Refused<RegistrarAvailability>(failure)
            : ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(reply.Value);
    }

    /// <summary>Registers a domain, unless the account already holds it, and sets its renewal.</summary>
    /// <param name="context">The account, the name, the period, the options, the contacts and the attributes.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, <c>AlreadyApplied</c> for a domain the account holds or an order Dynadot already has for it, or a
    /// refusal; a name Dynadot says is not available, and a premium name, are refused as unavailable, and an order
    /// with extended attributes is refused as <c>TldNotSupported</c> because Dynadot has no place for them.
    /// </returns>
    /// <exception cref="DynadotApiException">
    /// The domain is bought but the renewal setting that follows it was refused (<c>Incomplete</c>), so the work is
    /// not complete; the host repeats the registration, which finds the domain and sets the renewal again.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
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

        if (context.Years is < DynadotLimits.MinYears or > DynadotLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        if (!DynadotExtendedAttributes.CanBeSent(context.ExtendedAttributes))
        {
            return Refused(RegistrarRefusalReason.TldNotSupported);
        }

        if (!DynadotContacts.AreComplete(context.Contact, context.RoleContacts))
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        if (DynadotHostName.NormalizeServers(context.Nameservers) is not { } nameservers)
        {
            return Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var wanted = context.AutoRenew ? DynadotRenewOption.Auto : DynadotRenewOption.DoNot;
        var held = await _api.GetDomainAsync(connection, domain, ct);
        if (held.Failure is null)
        {
            return await AnswerFromHeldAsync(connection, held.Value, wanted, ct);
        }

        if (held.Failure != DynadotFailure.NotFound)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(held.Failure.Value);
        }

        var purchase = new DynadotPurchase(
            domain,
            context.Years,
            context.WhoisPrivacy,
            nameservers,
            DynadotContacts.RolesOf(context.Contact, context.RoleContacts));
        var reply = await _api.RegisterAsync(connection, purchase, ct);
        if (reply.Failure == DynadotFailure.OrderExists)
        {
            return DynadotOutcomes.AlreadyQueued(domain);
        }

        if (reply.Failure is { } failure)
        {
            return DynadotOutcomes.Refused<RegistrarOrder>(failure);
        }

        await ApplyRenewOptionAsync(connection, domain, wanted, null, ct);
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
            new RegistrarOrder(domain.Name, reply.Value.ExpiresAt, false));
    }

    /// <summary>Renews a domain, unless its expiry already shows the renewal.</summary>
    /// <param name="context">The account, the domain, the years and the expiry the host holds.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, <c>AlreadyApplied</c> when the expiry is already there or when Dynadot already has an order for the
    /// renewal, <c>NotFound</c> or a refusal. Without the expiry the host holds, a repeat of a renewal whose answer
    /// was lost cannot be told from a new one and renews again; the host always sends it.
    /// </returns>
    /// <exception cref="DynadotApiException">The domain shows no expiry, so the year to renew is not known.</exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        if (context.Years is < DynadotLimits.MinYears or > DynadotLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var loaded = await _loader.LoadDomainAsync(context.Connection, context.Domain, ct);
        if (loaded.Failure is { } loadFailure)
        {
            return DynadotOutcomes.ValueFailure<RegistrarOrder>(loadFailure);
        }

        var expires = loaded.Value.ExpiresAt
            ?? throw new DynadotApiException(
                DynadotOperations.GetDomain,
                DynadotUnavailableKind.Unexpected,
                null,
                DynadotApiException.NoRequest);
        if (context.CurrentExpiresAt is { } held && expires >= held.AddYears(context.Years))
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                new RegistrarOrder(loaded.Name.Name, expires, false));
        }

        var reply = await _api.RenewAsync(loaded.Connection, loaded.Name, context.Years, expires.UtcDateTime.Year, ct);
        if (reply.Failure == DynadotFailure.OrderExists)
        {
            return DynadotOutcomes.AlreadyQueued(loaded.Name);
        }

        return reply.Failure is { } failure
            ? DynadotOutcomes.ValueFailure<RegistrarOrder>(failure)
            : ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                new RegistrarOrder(loaded.Name.Name, reply.Value.ExpiresAt, false));
    }

    /// <summary>Answers a registration from a domain the account already holds.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="held">What the account holds.</param>
    /// <param name="wanted">The renewal setting the registration asked for.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A refusal when the domain is in a final state, otherwise <c>AlreadyApplied</c>.</returns>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> AnswerFromHeldAsync(
        DynadotConnection connection,
        DynadotDomainInfo held,
        DynadotRenewOption wanted,
        CancellationToken ct)
    {
        if (held.Status != DynadotDomainStatus.Active)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        await ApplyRenewOptionAsync(connection, held.Name, wanted, held.RenewOption, ct);
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
            new RegistrarOrder(held.Name.Name, held.ExpiresAt, false));
    }

    /// <summary>Sets the renewal setting of a domain the account holds, unless it is already as wanted.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="wanted">The wanted setting.</param>
    /// <param name="current">The setting the account shows, or null when it is not known.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that ends when the setting is as wanted.</returns>
    /// <exception cref="DynadotApiException">Dynadot refused the setting, so the work is not complete.</exception>
    private async Task ApplyRenewOptionAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotRenewOption wanted,
        DynadotRenewOption? current,
        CancellationToken ct)
    {
        if (current == wanted)
        {
            return;
        }

        var reply = await _api.SetRenewOptionAsync(connection, domain, wanted, ct);
        if (reply.Failure is not null)
        {
            throw new DynadotApiException(
                DynadotOperations.SetRenewOption,
                DynadotUnavailableKind.Incomplete,
                null,
                DynadotApiException.NoRequest);
        }
    }

    /// <summary>Builds a refusal.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }
}
