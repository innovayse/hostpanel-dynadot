using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to Dynadot, in the plugin's own types. A refusal Dynadot gives is a failure in the reply;
/// an answer the plugin cannot trust is an exception, because then it does not know what happened. The names, contacts,
/// codes and keys that go in are already checked, so an adapter builds the call without validating them again.
/// </summary>
internal interface IDynadotApi
{
    /// <summary>Reads what the account holds for a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or not found when the account does not hold it.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply<DynadotDomainInfo>> GetDomainAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct);

    /// <summary>Asks whether a domain can be registered now.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability: a name Dynadot reports as premium is not available to this plugin.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply<RegistrarAvailability>> CheckAvailabilityAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct);

    /// <summary>Registers a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="purchase">The registration.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The expiry Dynadot confirms, or the refusal; a refusal means nothing was bought.</returns>
    /// <exception cref="DynadotApiException">
    /// Dynadot gave no answer the plugin can act on, or confirmed the registration without an expiry: whether money was
    /// spent is not known.
    /// </exception>
    Task<DynadotReply<DynadotExpiry>> RegisterAsync(
        DynadotConnection connection,
        DynadotPurchase purchase,
        CancellationToken ct);

    /// <summary>Renews a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="years">The years to add.</param>
    /// <param name="expiryYear">The year the registration now ends in, which Dynadot checks.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The expiry Dynadot confirms, or the refusal.</returns>
    /// <exception cref="DynadotApiException">
    /// Dynadot gave no answer the plugin can act on, or confirmed the renewal without an expiry.
    /// </exception>
    Task<DynadotReply<DynadotExpiry>> RenewAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        int years,
        int expiryYear,
        CancellationToken ct);

    /// <summary>Starts an incoming transfer.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="transfer">The transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted when Dynadot took the order, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> TransferInAsync(DynadotConnection connection, DynadotTransfer transfer, CancellationToken ct);

    /// <summary>Lists the incoming transfer orders of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The orders, or not found when Dynadot has none for the domain.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply<IReadOnlyList<DynadotTransferOrder>>> GetTransfersAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct);

    /// <summary>Cancels an incoming transfer order.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="order">The order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> CancelTransferAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotTransferOrder order,
        CancellationToken ct);

    /// <summary>Reads the authorization code of a domain, without a new one and without unlocking.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code, or the refusal. Secret.</returns>
    /// <exception cref="DynadotApiException">
    /// Dynadot gave no answer the plugin can act on, or answered without a code.
    /// </exception>
    Task<DynadotReply<RegistrarEppCode>> GetAuthCodeAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        CancellationToken ct);

    /// <summary>Replaces the nameservers of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="nameservers">The complete list, checked and not empty.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> SetNameserversAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        IReadOnlyList<string> nameservers,
        CancellationToken ct);

    /// <summary>Changes the renewal setting of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="option">The wanted setting.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> SetRenewOptionAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotRenewOption option,
        CancellationToken ct);

    /// <summary>Changes the WHOIS privacy level of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="privacy">The wanted level.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> SetPrivacyAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotPrivacy privacy,
        CancellationToken ct);

    /// <summary>Changes the registrar lock of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="locked">True to lock the domain, false to unlock it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> SetLockAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        bool locked,
        CancellationToken ct);

    /// <summary>Reads a contact of the account.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="contactId">The id of the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, or not found. Personal data.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply<RegistrarContact>> GetContactAsync(
        DynadotConnection connection,
        DynadotContactId contactId,
        CancellationToken ct);

    /// <summary>Creates a contact in the account.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="contact">The contact, normalized and complete. Personal data.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The id Dynadot gives to the contact, or the refusal.</returns>
    /// <exception cref="DynadotApiException">
    /// Dynadot gave no answer the plugin can act on, or confirmed the contact without an id.
    /// </exception>
    Task<DynadotReply<DynadotContactId>> CreateContactAsync(
        DynadotConnection connection,
        RegistrarContact contact,
        CancellationToken ct);

    /// <summary>Makes one contact the registrant, administrator, technical and billing contact of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="contactId">The id of the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> SetContactsAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        DynadotContactId contactId,
        CancellationToken ct);

    /// <summary>Adds a record to the zone of a domain, keeping the records it already holds.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="record">The record, checked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> AddRecordAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        RegistrarDnsRecord record,
        CancellationToken ct);

    /// <summary>Removes a record from the zone of a domain.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="record">The record, checked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> RemoveRecordAsync(
        DynadotConnection connection,
        DynadotDomainName domain,
        RegistrarDnsRecord record,
        CancellationToken ct);

    /// <summary>Reads the account itself, which proves that the key and the secret are accepted.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Accepted, or the refusal.</returns>
    /// <exception cref="DynadotApiException">Dynadot gave no answer the plugin can act on.</exception>
    Task<DynadotReply> GetAccountAsync(DynadotConnection connection, CancellationToken ct);
}
