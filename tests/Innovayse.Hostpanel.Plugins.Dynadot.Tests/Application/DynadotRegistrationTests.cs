using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>Availability and registration: what is sent, what is refused locally and what a repeat does.</summary>
public sealed class DynadotRegistrationTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Builds the context of a registration.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="autoRenew">Whether the domain renews by itself.</param>
    /// <returns>The context.</returns>
    private static RegistrarRegisterContext Context(DynadotHarness harness, bool autoRenew = false)
    {
        return new RegistrarRegisterContext(
            harness.Connection(),
            Name,
            2,
            true,
            autoRenew,
            ["ns1.example.net", "ns2.example.net"],
            DynadotHarness.Contact());
    }

    /// <summary>A free name is available, a taken or premium name is not, and the search is not signed.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_FreeTakenAndPremium_AreTold()
    {
        var harness = new DynadotHarness();
        harness.Server.Taken.Add("taken.com");
        harness.Server.Premium.Add("premium.com");

        var free = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "Free.com"),
            CancellationToken.None);
        var taken = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "taken.com"),
            CancellationToken.None);
        var premium = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "premium.com"),
            CancellationToken.None);

        Assert.True(free.Value?.IsAvailable);
        Assert.False(taken.Value?.IsAvailable);
        Assert.False(premium.Value?.IsAvailable);
        Assert.All(harness.Server.Requests, request => Assert.Empty(request.Signature));
        Assert.Equal("/restful/v2/domains/free.com/search", harness.Server.Requests[0].PathAndQuery);
    }

    /// <summary>A name that cannot be a domain is not available and nothing is sent.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_NameThatIsNotADomain_IsRefusedLocally()
    {
        var harness = new DynadotHarness();

        var result = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "a/b.com"),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A registration sends the contact in every role, the nameservers and the privacy.</summary>
    [Fact]
    public async Task RegisterAsync_NewDomain_RegistersAndSetsTheRenewal()
    {
        var harness = new DynadotHarness();

        var result = await harness.Plugin.RegisterAsync(Context(harness, true), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.False(result.Value?.RequiresPolling);
        Assert.Equal(harness.Server.DomainOf(Name).Expires, result.Value?.ExpiresAt);
        Assert.Equal("full", harness.Server.DomainOf(Name).Privacy);
        Assert.Equal("auto", harness.Server.DomainOf(Name).RenewOption);
        Assert.Equal(new[] { "ns1.example.net", "ns2.example.net" }, harness.Server.DomainOf(Name).Nameservers);
        var sent = harness.Server.Requests.Single(request => request.PathEndsWith("/register"));
        foreach (var role in new[] { "registrant_contact", "admin_contact", "tech_contact", "billing_contact" })
        {
            Assert.Contains("\"" + role + "\":{", sent.Body, StringComparison.Ordinal);
        }

        Assert.Equal(0, harness.Server.BadSignatures);
    }

    /// <summary>A registration without auto renewal sets the renewal to do not, not the account default.</summary>
    [Fact]
    public async Task RegisterAsync_WithoutAutoRenew_SetsDoNot()
    {
        var harness = new DynadotHarness();

        await harness.Plugin.RegisterAsync(Context(harness), CancellationToken.None);

        Assert.Equal("donot", harness.Server.DomainOf(Name).RenewOption);
    }

    /// <summary>A domain the account already holds is the earlier attempt: nothing is bought again.</summary>
    [Fact]
    public async Task RegisterAsync_HeldDomain_IsAlreadyApplied()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, domain => domain.RenewOption = "auto");

        var result = await harness.Plugin.RegisterAsync(Context(harness, true), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.DoesNotContain(harness.Server.Requests, request => request.Method == HttpMethod.Post);
    }

    /// <summary>A held domain in a final state that is not active is refused, not reported as registered.</summary>
    [Fact]
    public async Task RegisterAsync_HeldDomainThatEnded_IsRefused()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, domain => domain.Status = "deleted by registry");

        var result = await harness.Plugin.RegisterAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
    }

    /// <summary>The refusals Dynadot documents become the SDK's reasons.</summary>
    [Fact]
    public async Task RegisterAsync_TakenPremiumAndNoFunds_AreRefusedWithTheirReasons()
    {
        var taken = new DynadotHarness();
        taken.Server.Taken.Add(Name);
        var premium = new DynadotHarness();
        premium.Server.Premium.Add(Name);
        var poor = new DynadotHarness();
        poor.Server.OutOfFunds = true;

        var takenResult = await taken.Plugin.RegisterAsync(Context(taken), CancellationToken.None);
        var premiumResult = await premium.Plugin.RegisterAsync(Context(premium), CancellationToken.None);
        var poorResult = await poor.Plugin.RegisterAsync(Context(poor), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, takenResult.Reason);
        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, premiumResult.Reason);
        Assert.Equal(RegistrarRefusalReason.InsufficientFunds, poorResult.Reason);
        Assert.False(poor.Server.Holds(Name));
    }

    /// <summary>A repeat that meets the queued order of the first try finds it instead of throwing.</summary>
    [Fact]
    public async Task RegisterAsync_OrderExistsAlready_FindsTheEarlierOrder()
    {
        var harness = new DynadotHarness();
        harness.Server.Queued.Add(Name);

        var result = await harness.Plugin.RegisterAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.True(result.Value?.RequiresPolling);
        Assert.False(harness.Server.Holds(Name));
    }

    /// <summary>A bought domain whose renewal setting is refused throws the incomplete kind.</summary>
    [Fact]
    public async Task RegisterAsync_RenewalSettingRefused_ThrowsIncomplete()
    {
        var harness = new DynadotHarness();
        harness.Server.RefuseRenewOption = true;

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => harness.Plugin.RegisterAsync(Context(harness, true), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Incomplete, thrown.Kind);
        Assert.True(harness.Server.Holds(Name));
    }

    /// <summary>Input that can never work is refused before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_DeterministicInputFaults_AreRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var context = Context(harness);
        var badPhone = DynadotHarness.Contact() with { Phone = "5550100" };
        var noCity = DynadotHarness.Contact() with { City = " " };
        var noKey = new RegistrarConnection(null, null, null, null, false);

        var cases = new[]
        {
            (context with { Years = 0 }, RegistrarRefusalReason.Other),
            (context with { Years = 11 }, RegistrarRefusalReason.Other),
            (context with { DomainName = "not a domain" }, RegistrarRefusalReason.DomainUnavailable),
            (context with { Nameservers = ["bad name"] }, RegistrarRefusalReason.NameserverInvalid),
            (context with { Contact = badPhone }, RegistrarRefusalReason.ContactInvalid),
            (context with { Contact = noCity }, RegistrarRefusalReason.ContactInvalid),
            (context with { Connection = noKey }, RegistrarRefusalReason.AccessDenied),
        };
        foreach (var (input, reason) in cases)
        {
            var result = await harness.Plugin.RegisterAsync(input, CancellationToken.None);

            Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
            Assert.Equal(reason, result.Reason);
        }

        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A registration whose answer was lost is found by the repeat, which also sets the renewal the first call did not.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_AnswerLost_TheRepeatFindsTheDomainAndSetsTheRenewal()
    {
        var harness = new DynadotHarness();
        harness.Server.LoseNextAnswer = true;

        await Assert.ThrowsAsync<DynadotApiException>(
            () => harness.Plugin.RegisterAsync(Context(harness, true), CancellationToken.None));
        var repeat = await harness.Plugin.RegisterAsync(Context(harness, true), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.True(harness.Server.Holds(Name));
        Assert.Equal("auto", harness.Server.DomainOf(Name).RenewOption);
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/register"));
    }

    /// <summary>A server error leaves the result unknown, so the registration throws.</summary>
    [Fact]
    public async Task RegisterAsync_ServerError_Throws()
    {
        var harness = new DynadotHarness();
        harness.Server.Fail = HttpStatusCode.ServiceUnavailable;

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => harness.Plugin.RegisterAsync(Context(harness), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.ServerError, thrown.Kind);
    }

    /// <summary>
    /// The first registration depends on the exact sentence that says the account does not hold the domain. When
    /// that sentence changes, the registration throws and orders nothing, instead of reading the change as a free name.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ChangedAbsenceSentence_ThrowsAndOrdersNothing()
    {
        var harness = new DynadotHarness();
        var handler = ScriptedHandler.Always(
            HttpStatusCode.NotFound,
            "{\"code\":404,\"message\":\"Not Found\",\"error\":{\"description\":"
            + "\"Can not find the domain in this account.\"}}");
        var plugin = new DynadotRegistrarPlugin(
            new ConfigurationBuilder().Build(),
            new RecordingLogger<DynadotRegistrarPlugin>(),
            new FakeTransport(handler),
            DynadotHarness.Deadline,
            new FakeTimeProvider(DynadotHarness.Now));

        var thrown = await Assert.ThrowsAsync<DynadotApiException>(
            () => plugin.RegisterAsync(Context(harness), CancellationToken.None));

        Assert.Equal(DynadotUnavailableKind.Unexpected, thrown.Kind);
        Assert.DoesNotContain(handler.Requests, request => request.PathEndsWith("/register"));
    }

    /// <summary>A role contact is sent in its own role, and a role without one gets the registrant.</summary>
    [Fact]
    public async Task RegisterAsync_RoleContacts_AreSentEachInItsRole()
    {
        var harness = new DynadotHarness();
        var admin = DynadotHarness.Contact() with { FirstName = "Alex" };
        var technical = DynadotHarness.Contact() with { FirstName = "Tim" };
        var context = Context(harness) with { RoleContacts = new RegistrarRoleContacts(admin, technical, null) };

        await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        var sent = harness.Server.Requests.Single(request => request.PathEndsWith("/register"));
        Assert.Equal("Jane Doe", sent.ContactNameOf("registrant_contact"));
        Assert.Equal("Alex Doe", sent.ContactNameOf("admin_contact"));
        Assert.Equal("Tim Doe", sent.ContactNameOf("tech_contact"));
        Assert.Equal("Jane Doe", sent.ContactNameOf("billing_contact"));
    }

    /// <summary>A role contact that is incomplete refuses the registration before anything is sent.</summary>
    [Fact]
    public async Task RegisterAsync_IncompleteRoleContact_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var billing = DynadotHarness.Contact() with { Email = string.Empty };
        var context = Context(harness) with { RoleContacts = new RegistrarRoleContacts(null, null, billing) };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// Extended attributes cannot be sent to Dynadot, so the registration is refused instead of losing them silently.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_ExtendedAttributes_AreRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var context = Context(harness) with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["company_number"] = "12345" },
        };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Dynadot has no consent member, so an agreement changes nothing that is sent.</summary>
    [Fact]
    public async Task RegisterAsync_WithAnAgreement_SendsTheSameBody()
    {
        var plain = new DynadotHarness();
        var agreed = new DynadotHarness();
        var agreement = new RegistrarAgreement("203.0.113.7", DynadotHarness.Now);

        await plain.Plugin.RegisterAsync(Context(plain), CancellationToken.None);
        await agreed.Plugin.RegisterAsync(Context(agreed) with { Agreement = agreement }, CancellationToken.None);

        var plainBody = plain.Server.Requests.Single(request => request.PathEndsWith("/register")).Body;
        var agreedBody = agreed.Server.Requests.Single(request => request.PathEndsWith("/register")).Body;
        Assert.Equal(plainBody, agreedBody);
    }

    /// <summary>An available premium name is not available here and says why; a taken name says nothing.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_PremiumAndTakenNames_CarryTheirReasons()
    {
        var harness = new DynadotHarness();
        harness.Server.Taken.Add("taken.com");
        harness.Server.Premium.Add("premium.com");

        var premium = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "premium.com"),
            CancellationToken.None);
        var taken = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "taken.com"),
            CancellationToken.None);
        var free = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection(), "free.com"),
            CancellationToken.None);

        Assert.Equal(RegistrarAvailabilityReason.Premium, premium.Value?.Reason);
        Assert.Null(premium.Value?.PremiumPrice);
        Assert.Null(taken.Value?.Reason);
        Assert.Null(free.Value?.Reason);
    }
}
