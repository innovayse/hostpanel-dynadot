using System.Net;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Infrastructure;

/// <summary>A refusal is placed only from a documented status or a whole documented sentence.</summary>
public sealed class DynadotFailuresTests
{
    /// <summary>Classifies a refusal.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="sentence">The sentence, or null.</param>
    /// <param name="subject">The domain the call is about, or null.</param>
    /// <returns>The failure, or null when the plugin cannot act on the answer.</returns>
    private static DynadotFailure? Classify(HttpStatusCode status, string? sentence, string? subject = "example.com")
    {
        return DynadotFailures.Classify(new DynadotError(status, sentence), subject);
    }

    /// <summary>The documented statuses map to their failures whatever the sentence is.</summary>
    [Fact]
    public void Classify_DocumentedStatuses_MapByStatus()
    {
        Assert.Equal(DynadotFailure.AccessDenied, Classify(HttpStatusCode.Unauthorized, null));
        Assert.Equal(DynadotFailure.InsufficientFunds, Classify(HttpStatusCode.PaymentRequired, "Insufficient funds."));
        Assert.Equal(DynadotFailure.StateConflict, Classify(HttpStatusCode.Forbidden, "This domain cant renew yet."));
        Assert.Equal(DynadotFailure.StateConflict, Classify(HttpStatusCode.Conflict, "The domain is disabled."));
        Assert.Equal(DynadotFailure.InvalidRequest, Classify(HttpStatusCode.BadRequest, "Something is wrong."));
    }

    /// <summary>A whole documented sentence gives a finer failure.</summary>
    [Fact]
    public void Classify_DocumentedSentences_GiveTheFinerFailure()
    {
        Assert.Equal(
            DynadotFailure.AccessDenied,
            Classify(HttpStatusCode.Forbidden, "Your account is unable to submit new orders."));
        Assert.Equal(
            DynadotFailure.DomainUnavailable,
            Classify(HttpStatusCode.Conflict, "The domain is not available"));
        Assert.Equal(
            DynadotFailure.DomainUnavailable,
            Classify(HttpStatusCode.Conflict, "This domain is a premium domain, please use register_premium option."));
        Assert.Equal(
            DynadotFailure.ContactInvalid,
            Classify(HttpStatusCode.BadRequest, "The zip/postal code for this contact record is invalid."));
        Assert.Equal(
            DynadotFailure.NameserverInvalid,
            Classify(HttpStatusCode.BadRequest, "The name server must be a registered server."));
        Assert.Equal(
            DynadotFailure.AccessDenied,
            Classify(HttpStatusCode.NotFound, "Can not find the account."));
    }

    /// <summary>A sentence is compared whole: a longer text or another case is not the documented sentence.</summary>
    [Fact]
    public void Classify_SentenceThatOnlyContainsADocumentedOne_IsNotTakenForIt()
    {
        Assert.Equal(
            DynadotFailure.StateConflict,
            Classify(HttpStatusCode.Conflict, "Error: The domain is not available for you."));
        Assert.Equal(
            DynadotFailure.InvalidRequest,
            Classify(HttpStatusCode.BadRequest, "the name server must be a registered server."));
    }

    /// <summary>A 404 is an absence only for a documented sentence, and the one naming the domain is exact.</summary>
    [Fact]
    public void Classify_NotFound_NeedsADocumentedSentenceForTheDomainAsked()
    {
        Assert.Equal(
            DynadotFailure.NotFound,
            Classify(HttpStatusCode.NotFound, "Can not find the domain in the account."));
        Assert.Equal(
            DynadotFailure.NotFound,
            Classify(HttpStatusCode.NotFound, "Can not find the example.com in the account."));
        Assert.Equal(
            DynadotFailure.NotFound,
            Classify(HttpStatusCode.NotFound, "Can not find the transferring order in the domain."));
        Assert.Null(Classify(HttpStatusCode.NotFound, "Can not find the other.com in the account."));
        Assert.Null(Classify(HttpStatusCode.NotFound, "Can not find the example.com in the account.", null));
        Assert.Null(Classify(HttpStatusCode.NotFound, null));
        Assert.Null(Classify(HttpStatusCode.NotFound, "Page not found"));
    }

    /// <summary>A sentence that says an earlier order may still be running is never a refusal.</summary>
    [Fact]
    public void Classify_EarlierOrderStillRunning_IsNotARefusal()
    {
        Assert.Null(Classify(HttpStatusCode.Conflict, "Order exists already."));
        Assert.Null(Classify(HttpStatusCode.BadRequest, "There is another command processing for example.com"));
    }

    /// <summary>A status the documentation does not give for a refusal is not placed.</summary>
    /// <param name="status">The HTTP status.</param>
    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.MethodNotAllowed)]
    [InlineData(HttpStatusCode.Gone)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public void Classify_UndocumentedStatus_IsNotPlaced(HttpStatusCode status)
    {
        Assert.Null(Classify(status, "Invalid."));
    }

    /// <summary>The reader keeps the sentence of a refusal of a sensible size and drops anything else.</summary>
    [Fact]
    public void ErrorReader_KeepsAShortSentenceAndDropsTheRest()
    {
        var kept = DynadotErrorReader.Read(
            HttpStatusCode.Conflict,
            "{\"code\":409,\"message\":\"Conflict\",\"error\":{\"description\":\" The domain is not available \"}}");
        var huge = DynadotErrorReader.Read(
            HttpStatusCode.Conflict,
            "{\"error\":{\"description\":\"" + new string('x', 400) + "\"}}");
        var html = DynadotErrorReader.Read(HttpStatusCode.Conflict, "<html>nope</html>");

        Assert.Equal("The domain is not available", kept.Description);
        Assert.Null(huge.Description);
        Assert.Null(html.Description);
        Assert.DoesNotContain("not available", kept.ToString(), StringComparison.Ordinal);
    }
}
