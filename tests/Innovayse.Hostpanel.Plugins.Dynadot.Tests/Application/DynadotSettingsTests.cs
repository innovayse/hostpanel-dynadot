using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>The settings of a held domain: nameservers, the switches and the contact.</summary>
public sealed class DynadotSettingsTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Counts the changes the fake received.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The number of requests that are not reads.</returns>
    private static int Changes(DynadotHarness harness)
    {
        return harness.Server.Requests.Count(request => request.Method != HttpMethod.Get);
    }

    /// <summary>Nameservers are replaced once; the same list in another order and case is already applied.</summary>
    [Fact]
    public async Task SetNameserversAsync_ReplacesOnce_AndIgnoresOrderAndCase()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarNameserversContext(
            harness.Connection(),
            harness.DomainOf(Name),
            ["NS1.Example.net", "ns2.example.net."]);

        var first = await harness.Plugin.SetNameserversAsync(context, CancellationToken.None);
        var second = await harness.Plugin.SetNameserversAsync(
            context with { Nameservers = ["ns2.example.net", "ns1.example.net"] },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(new[] { "ns1.example.net", "ns2.example.net" }, domain.Nameservers);
        Assert.Equal(1, Changes(harness));
    }

    /// <summary>An empty or malformed nameserver list is refused before anything is sent.</summary>
    [Fact]
    public async Task SetNameserversAsync_BadList_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);

        var empty = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection(), harness.DomainOf(Name), []),
            CancellationToken.None);
        var bad = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection(), harness.DomainOf(Name), ["not a host"]),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, empty.Reason);
        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, bad.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The renewal switch writes the words of the documentation and is idempotent.</summary>
    [Fact]
    public async Task SetAutoRenewAsync_WritesTheWord_AndIsIdempotent()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var on = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true);

        var first = await harness.Plugin.SetAutoRenewAsync(on, CancellationToken.None);
        var second = await harness.Plugin.SetAutoRenewAsync(on, CancellationToken.None);
        var off = await harness.Plugin.SetAutoRenewAsync(on with { Enabled = false }, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(PanelOperationOutcome.Succeeded, off.Outcome);
        Assert.Equal("donot", domain.RenewOption);
    }

    /// <summary>A domain that follows the account default is not taken for either state.</summary>
    [Fact]
    public async Task SetAutoRenewAsync_ResetSetting_IsChangedEitherWay()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.RenewOption = "reset");

        var result = await harness.Plugin.SetAutoRenewAsync(
            new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), false),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("donot", domain.RenewOption);
    }

    /// <summary>Privacy is on as full and off as off, and partial privacy is changed either way.</summary>
    [Fact]
    public async Task SetWhoisPrivacyAsync_UsesFullAndOff()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, held => held.Privacy = "partial");
        var on = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true);

        var first = await harness.Plugin.SetWhoisPrivacyAsync(on, CancellationToken.None);
        var second = await harness.Plugin.SetWhoisPrivacyAsync(on, CancellationToken.None);
        var off = await harness.Plugin.SetWhoisPrivacyAsync(on with { Enabled = false }, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(PanelOperationOutcome.Succeeded, off.Outcome);
        Assert.Equal("off", domain.Privacy);
    }

    /// <summary>The registrar lock is switched once each way and a repeat is already applied.</summary>
    [Fact]
    public async Task SetRegistrarLockAsync_SwitchesOnceEachWay()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var off = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), false);

        var first = await harness.Plugin.SetRegistrarLockAsync(off, CancellationToken.None);
        var second = await harness.Plugin.SetRegistrarLockAsync(off, CancellationToken.None);
        var on = await harness.Plugin.SetRegistrarLockAsync(off with { Enabled = true }, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(PanelOperationOutcome.Succeeded, on.Outcome);
        Assert.True(domain.Locked);
    }

    /// <summary>The settings of a domain the account does not hold are not found, and nothing is changed.</summary>
    [Fact]
    public async Task TheSwitches_OnAnUnknownDomain_AreNotFound()
    {
        var harness = new DynadotHarness();
        var flag = new RegistrarFlagContext(harness.Connection(), harness.DomainOf(Name), true);

        var renew = await harness.Plugin.SetAutoRenewAsync(flag, CancellationToken.None);
        var privacy = await harness.Plugin.SetWhoisPrivacyAsync(flag, CancellationToken.None);
        var locked = await harness.Plugin.SetRegistrarLockAsync(flag, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, renew.Outcome);
        Assert.Equal(PanelOperationOutcome.NotFound, privacy.Outcome);
        Assert.Equal(PanelOperationOutcome.NotFound, locked.Outcome);
        Assert.Equal(0, Changes(harness));
    }

    /// <summary>The contact is read from the account and its name and phone number are put in the SDK's form.</summary>
    [Fact]
    public async Task GetContactAsync_ReadsTheRegistrant()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetContactAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("Max", result.Value?.FirstName);
        Assert.Equal("Mustermann", result.Value?.LastName);
        Assert.Equal("+49.5550100456", result.Value?.Phone);
    }

    /// <summary>A domain without a registrant contact has none to read.</summary>
    [Fact]
    public async Task GetContactAsync_NoRegistrant_IsNotFound()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, held => held.RegistrantContactId = 0);

        var result = await harness.Plugin.GetContactAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>A new contact is created once and assigned in every role; the same one again is applied.</summary>
    [Fact]
    public async Task SetContactAsync_CreatesOnce_AndAssignsTheContactInEveryRole()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var contact = DynadotHarness.Contact();
        var context = new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), contact);
        var before = harness.Server.ContactCount;

        var first = await harness.Plugin.SetContactAsync(context, CancellationToken.None);
        var second = await harness.Plugin.SetContactAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(before + 1, harness.Server.ContactCount);
        Assert.Equal("Jane Doe", harness.Server.RegistrantOf(Name)["name"]?.GetValue<string>());
        var assign = harness.Server.Requests.Single(
            request => request.PathEndsWith("/contacts") && request.Method == HttpMethod.Put);
        var id = domain.RegistrantContactId;
        Assert.Contains("\"registrant_contact_id\":" + id, assign.Body, StringComparison.Ordinal);
        Assert.Contains("\"billing_contact_id\":" + id, assign.Body, StringComparison.Ordinal);
    }

    /// <summary>An incomplete contact is refused before anything is sent.</summary>
    [Fact]
    public async Task SetContactAsync_IncompleteContact_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var contact = DynadotHarness.Contact() with { Phone = "not a phone" };

        var result = await harness.Plugin.SetContactAsync(
            new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), contact),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Extended attributes cannot be sent to Dynadot, so the change is refused without a request.</summary>
    [Fact]
    public async Task SetContactAsync_ExtendedAttributes_AreRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var context = new RegistrarContactContext(
            harness.Connection(),
            harness.DomainOf(Name),
            DynadotHarness.Contact())
        {
            ExtendedAttributes = new Dictionary<string, string> { ["company_number"] = "12345" },
        };

        var result = await harness.Plugin.SetContactAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A role that would get a contact of its own is refused, because the roles held are not read.</summary>
    [Fact]
    public async Task SetContactAsync_RoleWithItsOwnContact_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var technical = DynadotHarness.Contact() with { FirstName = "Tim" };
        var context = new RegistrarContactContext(
            harness.Connection(),
            harness.DomainOf(Name),
            DynadotHarness.Contact())
        {
            RoleContacts = new RegistrarRoleContacts(null, technical, null),
        };

        var result = await harness.Plugin.SetContactAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Role contacts that equal the registrant are applied like the one contact.</summary>
    [Fact]
    public async Task SetContactAsync_RolesEqualToTheRegistrant_AreAppliedLikeOneContact()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        var contact = DynadotHarness.Contact();
        var context = new RegistrarContactContext(harness.Connection(), harness.DomainOf(Name), contact)
        {
            RoleContacts = new RegistrarRoleContacts(contact, contact, contact),
        };

        var result = await harness.Plugin.SetContactAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
    }
}
