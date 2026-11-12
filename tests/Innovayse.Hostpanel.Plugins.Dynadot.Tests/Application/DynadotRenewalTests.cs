using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Application;

/// <summary>Renewal: the year Dynadot checks, the expiry the host holds, and what a repeat does.</summary>
public sealed class DynadotRenewalTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>A renewal sends the year of the expiry Dynadot shows and answers the new expiry.</summary>
    [Fact]
    public async Task RenewAsync_SendsTheExpiryYear_AndAnswersTheNewExpiry()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var held = domain.Expires;

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 2, held),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(held.AddYears(2), result.Value?.ExpiresAt);
        Assert.Equal(held.AddYears(2), domain.Expires);
        var sent = harness.Server.Requests.Single(request => request.PathEndsWith("/renew"));
        Assert.Equal("{\"duration\":2,\"year\":" + held.UtcDateTime.Year + "}", sent.Body);
    }

    /// <summary>A repeat with the expiry the host holds finds the work done and renews nothing more.</summary>
    [Fact]
    public async Task RenewAsync_RepeatWithTheHeldExpiry_IsAlreadyApplied()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);
        await harness.Plugin.RenewAsync(context, CancellationToken.None);

        var repeat = await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/renew"));
    }

    /// <summary>A repeat after a lost answer finds the renewal through the expiry the host holds.</summary>
    [Fact]
    public async Task RenewAsync_AnswerLost_TheRepeatFindsTheRenewal()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);
        harness.Server.LoseNextAnswer = true;

        await Assert.ThrowsAsync<DynadotApiException>(() => harness.Plugin.RenewAsync(context, CancellationToken.None));
        var repeat = await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal(new DateTimeOffset(2028, 3, 1, 0, 0, 0, TimeSpan.Zero), domain.Expires);
    }

    /// <summary>
    /// A renewal that meets the queued order of an earlier try is found, not refused, and keeps polling like a
    /// registration or a transfer that meets its earlier order.
    /// </summary>
    [Fact]
    public async Task RenewAsync_OrderExistsAlready_IsAlreadyAppliedAndKeepsPolling()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name, queued => queued.RenewalQueued = true);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, domain.Expires);

        var result = await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(Name, result.Value?.RegistrarRef);
        Assert.True(result.Value?.RequiresPolling);
        Assert.Null(result.Value?.ExpiresAt);
        Assert.Single(harness.Server.Requests, request => request.PathEndsWith("/renew"));
        Assert.Equal(new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero), domain.Expires);
    }

    /// <summary>Without the expiry the host holds, a repeat cannot be told from a new renewal.</summary>
    [Fact]
    public async Task RenewAsync_WithoutTheHeldExpiry_RenewsAgainOnARepeat()
    {
        var harness = new DynadotHarness();
        var domain = harness.Hold(Name);
        var context = new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, null);

        await harness.Plugin.RenewAsync(context, CancellationToken.None);
        await harness.Plugin.RenewAsync(context, CancellationToken.None);

        Assert.Equal(new DateTimeOffset(2029, 3, 1, 0, 0, 0, TimeSpan.Zero), domain.Expires);
    }

    /// <summary>The refusals Dynadot documents become reasons, and a domain it does not hold is not found.</summary>
    [Fact]
    public async Task RenewAsync_NoFundsUnknownDomainAndBadYears_AreAnsweredWithoutThrowing()
    {
        var harness = new DynadotHarness();
        harness.Hold(Name);
        harness.Server.OutOfFunds = true;

        var poor = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 1, null),
            CancellationToken.None);
        var unknown = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf("nothing.com"), 1, null),
            CancellationToken.None);
        var before = harness.Server.Requests.Count;
        var years = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection(), harness.DomainOf(Name), 0, null),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.InsufficientFunds, poor.Reason);
        Assert.Equal(PanelOperationOutcome.NotFound, unknown.Outcome);
        Assert.Equal(PanelOperationOutcome.Refused, years.Outcome);
        Assert.Equal(before, harness.Server.Requests.Count);
    }
}
