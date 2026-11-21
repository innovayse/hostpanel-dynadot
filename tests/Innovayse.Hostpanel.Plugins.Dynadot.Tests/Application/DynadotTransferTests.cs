using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>
/// The transfer in, the check on a waiting order, the cancellation and the preparation of a transfer away. A domain
/// that has not arrived is not in the account, so these operations look at the orders too.
/// </summary>
public sealed class DynadotTransferTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>Builds the context of a transfer in.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext Context(DynadotHarness harness)
    {
        return new RegistrarTransferContext(harness.Connection(), Name, " AUTH-1 ", true, DynadotHarness.Contact());
    }

    /// <summary>A transfer is ordered once with the code, the contact and the one year period, and is polled.</summary>
    [Fact]
    public async Task TransferAsync_NewTransfer_OrdersItAndAsksToPoll()
    {
        var harness = new DynadotHarness();

        var result = await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.True(result.Value?.RequiresPolling);
        Assert.Equal(new[] { "Created" }, harness.Server.TransferStatuses(Name));
        var sent = harness.Server.Requests.Single(request => request.PathEndsWith("/transfer_in"));
        Assert.Contains("\"auth_code\":\"AUTH-1\"", sent.Body, StringComparison.Ordinal);
        Assert.Contains("\"duration\":1", sent.Body, StringComparison.Ordinal);
        Assert.Contains("\"privacy\":\"full\"", sent.Body, StringComparison.Ordinal);
    }

    /// <summary>A repeat finds the order that is still being worked on and orders nothing again.</summary>
    [Fact]
    public async Task TransferAsync_Repeated_FindsTheEarlierOrder()
    {
        var harness = new DynadotHarness();
        await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        var repeat = await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.True(repeat.Value?.RequiresPolling);
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/transfer_in"));
    }

    /// <summary>A transfer that meets the queued order of an earlier try finds it and keeps polling.</summary>
    [Fact]
    public async Task TransferAsync_OrderExistsAlready_FindsTheEarlierOrder()
    {
        var harness = new DynadotHarness();
        harness.Server.Queued.Add(Name);

        var result = await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.True(result.Value?.RequiresPolling);
        Assert.Empty(harness.Server.TransferStatuses(Name));
    }

    /// <summary>A repeat after a lost answer finds the order the first call placed.</summary>
    [Fact]
    public async Task TransferAsync_AnswerLost_TheRepeatFindsTheOrder()
    {
        var harness = new DynadotHarness();
        harness.Server.LoseNextAnswer = true;

        await Assert.ThrowsAnyAsync<Exception>(
            () => harness.Plugin.TransferAsync(Context(harness), CancellationToken.None));
        var repeat = await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Single(harness.Server.TransferStatuses(Name));
    }

    /// <summary>A transfer that finished without the domain showing yet is found, not ordered again.</summary>
    [Fact]
    public async Task TransferAsync_FinishedOrderBeforeTheDomainShows_IsFoundNotOrderedAgain()
    {
        var harness = new DynadotHarness();
        await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);
        harness.Server.FinishTransferWithoutDomain(Name);

        var repeat = await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);
        var check = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.True(check.Value?.RequiresPolling);
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/transfer_in"));
    }

    /// <summary>A domain the account holds is the finished transfer; a failed earlier order allows a new one.</summary>
    [Fact]
    public async Task TransferAsync_HeldDomainOrFailedEarlierOrder_AnswersAccordingly()
    {
        var held = new DynadotHarness();
        held.Hold(Name);
        var failed = new DynadotHarness();
        await failed.Plugin.TransferAsync(Context(failed), CancellationToken.None);
        failed.Server.FailTransfer(Name);

        var already = await held.Plugin.TransferAsync(Context(held), CancellationToken.None);
        var again = await failed.Plugin.TransferAsync(Context(failed), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, already.Outcome);
        Assert.False(already.Value?.RequiresPolling);
        Assert.Equal(PanelOperationOutcome.Succeeded, again.Outcome);
        Assert.Equal(2, failed.Server.TransferStatuses(Name).Count);
    }

    /// <summary>A transfer that cannot work is refused before anything is sent.</summary>
    [Fact]
    public async Task TransferAsync_DeterministicInputFaults_AreRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var context = Context(harness);

        var emptyCode = await harness.Plugin.TransferAsync(context with { EppCode = "  " }, CancellationToken.None);
        var badContact = await harness.Plugin.TransferAsync(
            context with { Contact = DynadotHarness.Contact() with { Email = string.Empty } },
            CancellationToken.None);
        var badName = await harness.Plugin.TransferAsync(context with { DomainName = "x" }, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, emptyCode.Reason);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, badContact.Reason);
        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, badName.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The check polls while the transfer waits and finishes with the expiry of the arrived domain.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_FollowsTheTransferToItsEnd()
    {
        var harness = new DynadotHarness();
        var none = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);
        await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);
        var waiting = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        harness.Server.CompleteTransfer(Name);
        var done = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, none.Outcome);
        Assert.True(waiting.Value?.RequiresPolling);
        Assert.False(done.Value?.RequiresPolling);
        Assert.Equal(harness.Server.DomainOf(Name).Expires, done.Value?.ExpiresAt);
    }

    /// <summary>An order that failed is refused so the host stops waiting for it.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_FailedOrder_IsRefused()
    {
        var harness = new DynadotHarness();
        await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);
        harness.Server.FailTransfer(Name);

        var result = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
    }

    /// <summary>A held domain that is not active any more is refused.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_HeldDomainThatEnded_IsRefused()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name, domain => domain.Status = "expired");

        var result = await harness.Plugin.CheckDomainActiveAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
    }

    /// <summary>A waiting transfer is cancelled once, and a repeat is already applied.</summary>
    [Fact]
    public async Task CancelTransferAsync_CancelsTheWaitingOrderOnce()
    {
        var harness = new DynadotHarness();
        await harness.Plugin.TransferAsync(Context(harness), CancellationToken.None);

        var first = await harness.Plugin.CancelTransferAsync(harness.ContextOf(Name), CancellationToken.None);
        var second = await harness.Plugin.CancelTransferAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(new[] { "Cancelled" }, harness.Server.TransferStatuses(Name));
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/cancel_transfer"));
    }

    /// <summary>A domain with no order is not found, and a held one cannot be cancelled.</summary>
    [Fact]
    public async Task CancelTransferAsync_NoOrderOrFinishedTransfer_IsNotFoundOrRefused()
    {
        var harness = new DynadotHarness();
        harness.Hold("held.com");

        var unknown = await harness.Plugin.CancelTransferAsync(harness.ContextOf(Name), CancellationToken.None);
        var finished = await harness.Plugin.CancelTransferAsync(harness.ContextOf("held.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, unknown.Outcome);
        Assert.Equal(PanelOperationOutcome.Refused, finished.Outcome);
        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, finished.Reason);
    }

    /// <summary>Preparing a transfer away unlocks the domain once.</summary>
    [Fact]
    public async Task InitiateOutgoingTransferAsync_UnlocksOnce()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);

        var first = await harness.Plugin.InitiateOutgoingTransferAsync(harness.ContextOf(Name), CancellationToken.None);
        var second = await harness.Plugin.InitiateOutgoingTransferAsync(
            harness.ContextOf(Name),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.False(domain.Locked);
    }

    /// <summary>The authorization code is read without a request to generate one or to unlock the domain.</summary>
    [Fact]
    public async Task GetEppCodeAsync_ReadsTheCodeWithoutChangingAnything()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);

        var result = await harness.Plugin.GetEppCodeAsync(harness.ContextOf(Name), CancellationToken.None);

        Assert.Equal("AUTH-CODE-1234", result.Value?.Code);
        Assert.True(domain.Locked);
        var read = harness.Server.Requests.Last();
        Assert.Equal(HttpMethod.Get, read.Method);
        Assert.EndsWith("/transfer_auth_code", read.PathAndQuery, StringComparison.Ordinal);
    }

    /// <summary>A role contact is sent in its own role, and a role without one gets the registrant.</summary>
    [Fact]
    public async Task TransferAsync_RoleContacts_AreSentEachInItsRole()
    {
        var harness = new DynadotHarness();
        var technical = DynadotHarness.Contact() with { FirstName = "Tim" };
        var billing = DynadotHarness.Contact() with { FirstName = "Bea" };
        var context = Context(harness) with { RoleContacts = new RegistrarRoleContacts(null, technical, billing) };

        await harness.Plugin.TransferAsync(context, CancellationToken.None);

        var sent = harness.Server.Requests.Single(request => request.PathEndsWith("/transfer_in"));
        Assert.Equal("Jane Doe", sent.ContactNameOf("registrant_contact"));
        Assert.Equal("Jane Doe", sent.ContactNameOf("admin_contact"));
        Assert.Equal("Tim Doe", sent.ContactNameOf("tech_contact"));
        Assert.Equal("Bea Doe", sent.ContactNameOf("billing_contact"));
    }

    /// <summary>A role contact that is incomplete refuses the transfer before anything is sent.</summary>
    [Fact]
    public async Task TransferAsync_IncompleteRoleContact_IsRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var admin = DynadotHarness.Contact() with { Phone = "not a phone" };
        var context = Context(harness) with { RoleContacts = new RegistrarRoleContacts(admin, null, null) };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A period other than the one year Dynadot allows is refused, not ignored.</summary>
    /// <param name="years">The period the host asks for.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(10)]
    public async Task TransferAsync_PeriodOtherThanOneYear_IsRefusedWithoutARequest(int years)
    {
        var harness = new DynadotHarness();

        var context = Context(harness) with { Years = years };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// Extended attributes cannot be sent to Dynadot, so the transfer is refused instead of losing them silently.
    /// </summary>
    [Fact]
    public async Task TransferAsync_ExtendedAttributes_AreRefusedWithoutARequest()
    {
        var harness = new DynadotHarness();
        var context = Context(harness) with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["nexus_category"] = "C11" },
        };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.TldNotSupported, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Dynadot has no consent member, so an agreement changes nothing that is sent.</summary>
    [Fact]
    public async Task TransferAsync_WithAnAgreement_SendsTheSameBody()
    {
        var plain = new DynadotHarness();
        var agreed = new DynadotHarness();
        var agreement = new RegistrarAgreement("203.0.113.7", DynadotHarness.Now);

        await plain.Plugin.TransferAsync(Context(plain), CancellationToken.None);
        await agreed.Plugin.TransferAsync(Context(agreed) with { Agreement = agreement }, CancellationToken.None);

        var plainBody = plain.Server.Requests.Single(request => request.PathEndsWith("/transfer_in")).Body;
        var agreedBody = agreed.Server.Requests.Single(request => request.PathEndsWith("/transfer_in")).Body;
        Assert.Equal(plainBody, agreedBody);
    }
}
