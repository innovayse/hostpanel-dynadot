using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>The DNS records of a zone Dynadot hosts.</summary>
public sealed class DynadotDnsTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Builds an A record.</summary>
    /// <param name="host">The host.</param>
    /// <param name="value">The value.</param>
    /// <returns>The record.</returns>
    private static RegistrarDnsRecord A(string host, string value)
    {
        return new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, host, value, 300, null);
    }

    /// <summary>The records of the apex and of the sub hosts are listed; a type not shown is left out.</summary>
    [Fact]
    public async Task GetDnsRecordsAsync_ListsTheRepresentableRecords()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, domain =>
        {
            domain.MainRecords = [("mx", "mail.example.net", "10"), ("caa", "0 issue \"ca.example.net\"", null)];
            domain.SubRecords = [("www", "a", "192.0.2.1", null)];
        });

        var result = await harness.Plugin.GetDnsRecordsAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(2, result.Value?.Count);
        Assert.Contains(result.Value!, r => r.Type == RegistrarDnsRecordType.Mx && r.Host == "@" && r.Priority == 10);
        Assert.Contains(result.Value!, r => r.Type == RegistrarDnsRecordType.A && r.Host == "www" && r.Ttl == 300);
    }

    /// <summary>A record is added to the zone as it is, never replacing it, and once only.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_AddsToTheCurrentZone_Once()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.SubRecords = [("blog", "a", "192.0.2.9", null)]);
        var record = A("www", "192.0.2.1");
        var context = new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), record);

        var first = await harness.Plugin.AddDnsRecordAsync(context, CancellationToken.None);
        var second = await harness.Plugin.AddDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(2, domain.SubRecords.Count);
        var sent = harness.Server.Requests.Single(request => request.Method == HttpMethod.Post);
        Assert.Contains("\"add_dns_to_current_setting\":true", sent.Body, StringComparison.Ordinal);
    }

    /// <summary>An apex record goes in the main list.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_ApexRecord_GoesInTheMainList()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var mx = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.net", 300, 10);

        await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), mx),
            CancellationToken.None);

        Assert.Equal(("mx", "mail.example.net", "10"), Assert.Single(domain.MainRecords));
    }

    /// <summary>A change is refused locally for a record Dynadot cannot take.</summary>
    [Fact]
    public async Task TheDnsChanges_RecordThatCannotWork_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var srv = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Srv, "_sip", "sip.example.net", 300, 10);
        var apexNs = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Ns, "@", "ns1.example.net", 300, null);

        var added = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), srv),
            CancellationToken.None);
        var removed = await harness.Plugin.DeleteDnsRecordAsync(
            new RegistrarDnsRecordRemovalContext(harness.Connection(), harness.DomainOf(Name), apexNs),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, added.Reason);
        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, removed.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A zone served elsewhere is not changed: Dynadot would move the domain to its own servers.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_ZoneServedElsewhere_IsRefusedAndNothingIsSent()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, domain => domain.GlueType = "name_servers");

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection(), harness.DomainOf(Name), A("www", "192.0.2.1")),
            CancellationToken.None);
        var listed = await harness.Plugin.GetDnsRecordsAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Empty(listed.Value!);
        Assert.DoesNotContain(harness.Server.Requests, request => request.Method != HttpMethod.Get);
    }

    /// <summary>An update adds the new record and removes the old one; a repeat finds it done.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_AddsTheNewAndRemovesTheOld_Once()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.SubRecords = [("www", "a", "192.0.2.1", null)]);
        var context = new RegistrarDnsRecordUpdateContext(
            harness.Connection(),
            harness.DomainOf(Name),
            A("www", "192.0.2.1"),
            A("www", "192.0.2.2"));

        var first = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);
        var second = await harness.Plugin.UpdateDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(("www", "a", "192.0.2.2", (string?)null), Assert.Single(domain.SubRecords));
    }

    /// <summary>A record in neither state is not found; a change of the time to live alone is refused.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_MissingRecordOrOnlyTtl_IsNotFoundOrRefused()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, held => held.SubRecords = [("www", "a", "192.0.2.1", null)]);

        var missing = await harness.Plugin.UpdateDnsRecordAsync(
            new RegistrarDnsRecordUpdateContext(
                harness.Connection(),
                harness.DomainOf(Name),
                A("api", "192.0.2.5"),
                A("api", "192.0.2.6")),
            CancellationToken.None);
        var ttlOnly = await harness.Plugin.UpdateDnsRecordAsync(
            new RegistrarDnsRecordUpdateContext(
                harness.Connection(),
                harness.DomainOf(Name),
                A("www", "192.0.2.1"),
                A("www", "192.0.2.1") with { Ttl = 60 }),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, missing.Outcome);
        Assert.Equal(PanelOperationOutcome.Refused, ttlOnly.Outcome);
        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, ttlOnly.Reason);
        Assert.DoesNotContain(harness.Server.Requests, request => request.Method != HttpMethod.Get);
    }

    /// <summary>A record is removed once with a signature, as every change is; a repeat is done.</summary>
    [Fact]
    public async Task DeleteDnsRecordAsync_RemovesOnce()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.SubRecords = [("www", "a", "192.0.2.1", null)]);
        var record = A("www", "192.0.2.1");
        var context = new RegistrarDnsRecordRemovalContext(harness.Connection(), harness.DomainOf(Name), record);

        var first = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);
        var second = await harness.Plugin.DeleteDnsRecordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Empty(domain.SubRecords);
        var sent = harness.Server.Requests.Single(request => request.Method == HttpMethod.Delete);
        Assert.NotEmpty(sent.Signature);
        Assert.Equal(0, harness.Server.BadSignatures);
    }
}
