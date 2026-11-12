using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>
/// The promises of the SDK's registrar contract that a compiler cannot see, checked against a fake Dynadot with the
/// checks the SDK ships for exactly this: repeats are safe, reads answer values, an unknown domain is not found.
/// </summary>
public sealed class DynadotRegistrarContractTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Counts the requests that were sent to a path with a method.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="suffix">The end of the path.</param>
    /// <returns>How many times the path was called with the method.</returns>
    private static int Calls(DynadotHarness harness, HttpMethod method, string suffix)
    {
        return harness.Server.Requests.Count(
            request => request.Method == method && request.PathAndQuery.EndsWith(suffix, StringComparison.Ordinal));
    }

    /// <summary>A registration repeated three times buys the domain once and keeps the reference.</summary>
    [Fact]
    public async Task RegisterAsync_Repeated_BuysOnceAndKeepsTheReference()
    {
        var harness = new DynadotHarness();
        var contact = DynadotHarness.Contact();
        var context = new RegistrarRegisterContext(harness.Connection(), Name, 1, false, true, [], contact);

        var first = await RegistrarContract.AssertRegisterIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(Name, first.Value?.RegistrarRef);
        Assert.Equal(1, Calls(harness, HttpMethod.Post, "/register"));
    }

    /// <summary>A transfer repeated three times is ordered once and keeps the reference.</summary>
    [Fact]
    public async Task TransferAsync_Repeated_OrdersOnceAndKeepsTheReference()
    {
        var harness = new DynadotHarness();
        var contact = DynadotHarness.Contact();
        var context = new RegistrarTransferContext(harness.Connection(), Name, "AUTH-1", false, contact);

        var first = await RegistrarContract.AssertTransferIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.True(first.Value?.RequiresPolling);
        Assert.Equal(1, Calls(harness, HttpMethod.Post, "/transfer_in"));
    }

    /// <summary>A renewal repeated three times renews once, through the expiry the host holds.</summary>
    [Fact]
    public async Task RenewAsync_Repeated_RenewsOnceThroughTheExpiry()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);

        var first = await RegistrarContract.AssertRenewIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(1, Calls(harness, HttpMethod.Post, "/renew"));
        Assert.Equal(new DateTimeOffset(2028, 3, 1, 0, 0, 0, TimeSpan.Zero), domain.Expires);
    }

    /// <summary>Cancelling a waiting transfer repeated three times cancels once.</summary>
    [Fact]
    public async Task CancelTransferAsync_Repeated_CancelsOnce()
    {
        var harness = new DynadotHarness();
        await harness.Plugin.TransferAsync(
            new RegistrarTransferContext(harness.Connection(), Name, "AUTH-1", false, DynadotHarness.Contact()),
            CancellationToken.None);

        await RegistrarContract.AssertCancelTransferIsIdempotentAsync(harness.Plugin, harness.ContextOf(Name));

        Assert.Equal(1, Calls(harness, HttpMethod.Post, "/cancel_transfer"));
    }

    /// <summary>Preparing an outgoing transfer repeated three times unlocks the domain once.</summary>
    [Fact]
    public async Task InitiateOutgoingTransferAsync_Repeated_UnlocksOnce()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);

        await RegistrarContract.AssertInitiateOutgoingTransferIsIdempotentAsync(
            harness.Plugin,
            harness.ContextOf(Name));

        Assert.False(domain.Locked);
        Assert.Equal(1, Calls(harness, HttpMethod.Put, "/domain_lock"));
    }

    /// <summary>The nameservers and the switches, repeated three times each, change the domain once each.</summary>
    [Fact]
    public async Task TheSettings_Repeated_ChangeOnce()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var on = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true);
        var off = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), false);
        var servers = new RegistrarNameserversContext(
            harness.Connection(),
            harness.DomainOf(Name),
            ["ns1.example.net", "ns2.example.net"]);

        await RegistrarContract.AssertSetNameserversIsIdempotentAsync(harness.Plugin, servers);
        await RegistrarContract.AssertSetAutoRenewIsIdempotentAsync(harness.Plugin, on);
        await RegistrarContract.AssertSetWhoisPrivacyIsIdempotentAsync(harness.Plugin, on);
        await RegistrarContract.AssertSetRegistrarLockIsIdempotentAsync(harness.Plugin, off);

        Assert.False(domain.Locked);
        Assert.Equal("auto", domain.RenewOption);
        Assert.Equal("full", domain.Privacy);
        Assert.Equal(new[] { "ns1.example.net", "ns2.example.net" }, domain.Nameservers);
        Assert.Equal(4, harness.Server.Requests.Count(request => request.Method == HttpMethod.Put));
    }

    /// <summary>Replacing the contact repeated three times creates the contact once.</summary>
    [Fact]
    public async Task SetContactAsync_Repeated_CreatesTheContactOnce()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var contact = DynadotHarness.Contact();
        var context = new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), contact);

        await RegistrarContract.AssertSetContactIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(1, Calls(harness, HttpMethod.Post, "/restful/v2/contacts"));
    }

    /// <summary>Adding, updating and deleting a record repeated three times each change the zone once.</summary>
    [Fact]
    public async Task TheDnsChanges_Repeated_ChangeTheZoneOnce()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.SubRecords = [("note", "txt", "hello", null)]);
        var added = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 300, null);
        var updated = added with { Value = "192.0.2.2" };
        var gone = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "note", "hello", 300, null);
        var registrar = harness.DomainOf(Name);

        await RegistrarContract.AssertAddDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordContext(harness.Connection(), registrar, added));
        await RegistrarContract.AssertUpdateDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordUpdateContext(harness.Connection(), registrar, added, updated));
        await RegistrarContract.AssertDeleteDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordRemovalContext(harness.Connection(), registrar, gone));

        Assert.Equal(("www", "a", "192.0.2.2", (string?)null), Assert.Single(domain.SubRecords));
    }

    /// <summary>Every read of a domain the account holds answers a value.</summary>
    [Fact]
    public async Task TheReads_OfAHeldDomain_AnswerValues()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, held => held.SubRecords = [("www", "a", "192.0.2.1", null)]);

        await RegistrarContract.AssertReadsAnswerValuesAsync(harness.Plugin, harness.ContextOf(Name));
    }

    /// <summary>Every operation answers not found, or not supported, for a domain the account does not hold.</summary>
    [Fact]
    public async Task EveryOperation_OnAnUnknownDomain_IsNotFoundOrNotSupported()
    {
        var harness = new DynadotHarness();

        await RegistrarContract.AssertUnknownDomainIsNotFoundAsync(
            harness.Plugin,
            harness.ContextOf("unknown.example.test"));
    }

    /// <summary>The price list is not supported, and nothing is sent.</summary>
    [Fact]
    public async Task GetTldPricingAsync_AnyAccount_IsNotSupportedAndSendsNothing()
    {
        var harness = new DynadotHarness();

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(harness.Connection()),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The connection test answers instead of throwing, for a good key and for a wrong secret.</summary>
    [Fact]
    public async Task TestConnectionAsync_GoodAndWrongSecret_AnswersInsteadOfThrowing()
    {
        var harness = new DynadotHarness();
        var wrong = harness.Connection() with { ApiKey = "wrong-secret" };

        var good = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(harness.Connection()));
        var refused = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(wrong));

        Assert.Equal(PanelConnectionOutcome.Connected, good.Outcome);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, refused.Outcome);
    }
}
