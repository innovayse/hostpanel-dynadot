using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The Dynadot domain registrar plugin: the entry point named in <c>plugin.json</c>. It implements the domain
/// operations of <see cref="IRegistrarOperationsPlugin"/> and, for the Integrations page, <see cref="IPluginStatus"/>,
/// and hands each one to the class that owns it. It is the one place that composes the Infrastructure client, since
/// the host builds the plugin from its configuration and the transport it passes in.
/// </summary>
/// <remarks>
/// <para>
/// One plugin serves one Dynadot account, which arrives in every call as a <see cref="RegistrarConnection"/>; the
/// plugin keeps no state between calls. A refusal, a domain the account does not hold and an operation Dynadot lacks
/// are outcomes. The plugin throws only when it does not know what happened. The key, the secret, the authorization
/// code, the contact and Dynadot's own sentences never reach a result, a log line or an exception message.
/// </para>
/// <para>
/// The optional interfaces are not implemented: Dynadot has no WHOIS lookup and no switch for DNS management, and its
/// e-mail forwarding documentation gives two different vocabularies for the same field, so the manifest declares none
/// of their capabilities.
/// </para>
/// </remarks>
public sealed class DynadotRegistrarPlugin : RegistrarProviderBase, IRegistrarOperationsPlugin, IPluginStatus
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "dynadot";

    /// <summary>The operations that sell a domain for a period.</summary>
    private readonly DynadotOrderOperations _orders;

    /// <summary>The operations around a transfer.</summary>
    private readonly DynadotTransferOperations _transfers;

    /// <summary>The operations that change or read the settings of a domain.</summary>
    private readonly DynadotSettingsOperations _settings;

    /// <summary>The DNS operations.</summary>
    private readonly DynadotDnsOperations _dns;

    /// <summary>The operation about the account.</summary>
    private readonly DynadotAccountOperations _account;

    /// <summary>Initializes the plugin; the host builds it from its configuration and its transport.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Dynadot.</param>
    public DynadotRegistrarPlugin(
        IConfiguration configuration,
        ILogger<DynadotRegistrarPlugin> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, DynadotLimits.ResponseDeadline, TimeProvider.System)
    {
    }

    /// <summary>Initializes the plugin with the deadline and the clock chosen by the caller.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches Dynadot.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock that runs the deadline of a call.</param>
    internal DynadotRegistrarPlugin(
        IConfiguration configuration,
        ILogger<DynadotRegistrarPlugin> logger,
        IPanelTransport transport,
        TimeSpan deadline,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        var api = new DynadotApiClient(new DynadotHttp(transport, deadline, time), logger);
        var loader = new DynadotDomainLoader(api);
        _orders = new DynadotOrderOperations(api, loader);
        _transfers = new DynadotTransferOperations(api, loader);
        _settings = new DynadotSettingsOperations(api, loader);
        _dns = new DynadotDnsOperations(api, loader);
        _account = new DynadotAccountOperations(api, logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        return _orders.CheckAvailabilityAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        return _orders.RegisterAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        return _transfers.TransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        return _orders.RenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.CheckDomainActiveAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.CancelTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.InitiateOutgoingTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.GetEppCodeAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        return _settings.SetNameserversAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetAutoRenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetWhoisPrivacyAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetRegistrarLockAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        return _settings.SetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _dns.GetDnsRecordsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        return _dns.AddDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        return _dns.UpdateDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        return _dns.DeleteDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Not supported. The price list of the API gives the prices of a top level domain in lists whose members the
    /// documentation does not describe, and a search gives prices for one name only.
    /// </remarks>
    public Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        return Task.FromResult(ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.NotSupported());
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        return _account.TestConnectionAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The status carries no connection, so it is built from the saved settings, and it is the connection test read as
    /// a health: healthy when Dynadot accepts the key and the signature, unavailable otherwise.
    /// </remarks>
    public Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        return _account.GetStatusAsync(DynadotSettings.ToConnection(GetConfig), ct);
    }
}
