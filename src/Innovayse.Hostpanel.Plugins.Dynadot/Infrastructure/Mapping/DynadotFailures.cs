using System.Net;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>
/// The one place that turns a refused call into a <see cref="DynadotFailure"/>. A refusal comes only from a documented
/// status (401 is access denied, 402 is insufficient funds) or from a documented sentence. Dynadot's error carries no
/// code of its own, only a sentence, so the sentence is the discriminator: it is compared whole and exactly with a
/// table of the sentences the documentation gives, and is never built from what the caller sent (the one placeholder
/// the documentation writes is filled with the checked domain name). Every other answer is left unclassified so the
/// caller throws: a 400, 403 or 409 whose sentence is not in a table, a 404 with a sentence that is not documented,
/// and any other status.
/// </summary>
internal static class DynadotFailures
{
    /// <summary>The placeholder the documentation writes where a sentence names the domain.</summary>
    private const string DomainPlaceholder = "[domain_name]";

    /// <summary>
    /// The start of the 400 sentence that says another command is still running. The documentation ends the sentence
    /// with a variable, a parameter or the domain name, so only the start is fixed and a name must follow it.
    /// </summary>
    private const string BusyPrefix = "There is another command processing for ";

    /// <summary>The 409 sentence that says an order for the same work exists and may still be running.</summary>
    private const string OrderExists = "Order exists already.";

    /// <summary>The 404 sentence that says the key does not belong to an account.</summary>
    private const string NoAccount = "Can not find the account.";

    /// <summary>The 404 sentences that say the account does not hold what the call is about.</summary>
    private static readonly string[] AbsentWithDomain =
    [
        "Can not find the domain in the account.",
        "Can not find the [domain_name] in the account.",
        "Can not find the [domain_name].",
        "Can not find the transferring order in the domain.",
        "No order found.",
        "Can not find the contact.",
    ];

    /// <summary>The 403 sentences that say the account itself may not order.</summary>
    private static readonly string[] AccountForbidden =
    [
        "Your account is unable to submit new orders.",
        "You are disabled from buying CNNIC domain.",
    ];

    /// <summary>The 409 sentences that say the name cannot be registered by this plugin.</summary>
    private static readonly string[] NotRegistrable =
    [
        "The domain is not available",
        "The domain is not available.",
        "This domain is a premium domain, please use register_premium option.",
        "This domain is a premium domain, please specify transfer premium.",
        "The central registry says that this is a premium domain.",
        "The domain is already owned by your account and cannot be purchased again.",
    ];

    /// <summary>The 400 sentences that say a contact field was rejected.</summary>
    private static readonly string[] ContactRejected =
    [
        "The zip/postal code for this contact record is invalid.",
        "The address exceeds the maximum length",
        "The phone_number is invalid. Only the digits 0-9, '-', '.', '(', ')' and ' ' are allowed.",
        "The phone_number is too long.",
        "The phone_cc is not a valid country code. Only the digits 0-9 are allowed.",
        "The contact info contains invalid characters",
        "No matching language, charset problem.",
    ];

    /// <summary>The 400 sentences that say a nameserver was rejected.</summary>
    private static readonly string[] NameserverRejected =
    [
        "Please enter a valid nameserver looks like this: ns1.example.com",
        "The name server must be a registered server.",
        "You can not use the same name server twice.",
        "The nameserver_list exceeds the maximum length",
    ];

    /// <summary>Decides why Dynadot refused a call.</summary>
    /// <param name="error">The parts of the answer the plugin may act on; 429 and 5xx never get here.</param>
    /// <param name="subject">The checked domain name the call is about, or null.</param>
    /// <returns>
    /// The failure, or null when the answer is not one the plugin can act on: a status the API does not document for a
    /// refusal, or a sentence that is not in a table of the documented ones.
    /// </returns>
    public static DynadotFailure? Classify(DynadotError error, string? subject)
    {
        var sentence = error.Description;
        return error.Status switch
        {
            HttpStatusCode.Unauthorized => DynadotFailure.AccessDenied,
            HttpStatusCode.PaymentRequired => DynadotFailure.InsufficientFunds,
            HttpStatusCode.Forbidden => Matches(AccountForbidden, sentence, null) ? DynadotFailure.AccessDenied : null,
            HttpStatusCode.NotFound => ClassifyAbsence(sentence, subject),
            HttpStatusCode.Conflict => ClassifyConflict(sentence),
            HttpStatusCode.BadRequest => ClassifyRejection(sentence),
            _ => null,
        };
    }

    /// <summary>Tells whether an answer says another command for the same name is still being carried out.</summary>
    /// <param name="error">The parts of the answer the plugin may act on.</param>
    /// <returns>
    /// True for a 400 whose sentence starts with the documented busy words and goes on with a name; the words alone,
    /// or followed by blanks only, are not the documented sentence.
    /// </returns>
    public static bool IsBusy(DynadotError error)
    {
        return error.Status == HttpStatusCode.BadRequest
            && error.Description is { } sentence
            && sentence.StartsWith(BusyPrefix, StringComparison.Ordinal)
            && !sentence.AsSpan(BusyPrefix.Length).IsWhiteSpace();
    }

    /// <summary>Decides what a 404 means.</summary>
    /// <param name="sentence">The sentence, or null.</param>
    /// <param name="subject">The checked domain name the call is about, or null.</param>
    /// <returns>
    /// Not found for a documented sentence that says the account does not hold what was asked for, access denied for
    /// the sentence that says the key has no account, and null for any other sentence.
    /// </returns>
    private static DynadotFailure? ClassifyAbsence(string? sentence, string? subject)
    {
        if (sentence == NoAccount)
        {
            return DynadotFailure.AccessDenied;
        }

        return Matches(AbsentWithDomain, sentence, subject) ? DynadotFailure.NotFound : null;
    }

    /// <summary>Decides what a 409 means.</summary>
    /// <param name="sentence">The sentence, or null.</param>
    /// <returns>
    /// Order exists for the sentence that says so, domain unavailable for a documented sentence that says the name
    /// cannot be registered, and null for any other sentence.
    /// </returns>
    private static DynadotFailure? ClassifyConflict(string? sentence)
    {
        if (sentence == OrderExists)
        {
            return DynadotFailure.OrderExists;
        }

        return Matches(NotRegistrable, sentence, null) ? DynadotFailure.DomainUnavailable : null;
    }

    /// <summary>Decides what a 400 means.</summary>
    /// <param name="sentence">The sentence, or null.</param>
    /// <returns>A contact or nameserver failure for a documented sentence, otherwise null.</returns>
    private static DynadotFailure? ClassifyRejection(string? sentence)
    {
        if (Matches(ContactRejected, sentence, null))
        {
            return DynadotFailure.ContactInvalid;
        }

        return Matches(NameserverRejected, sentence, null) ? DynadotFailure.NameserverInvalid : null;
    }

    /// <summary>Tells whether a sentence is one of the documented ones, whole and exactly.</summary>
    /// <param name="documented">The documented sentences; one may carry the placeholder of the domain name.</param>
    /// <param name="sentence">The sentence Dynadot gave, or null.</param>
    /// <param name="subject">The domain name that replaces the placeholder, or null when none applies.</param>
    /// <returns>True when the sentence equals a documented one with the placeholder filled in.</returns>
    private static bool Matches(string[] documented, string? sentence, string? subject)
    {
        if (sentence is null)
        {
            return false;
        }

        return documented.Any(template => template.Contains(DomainPlaceholder, StringComparison.Ordinal)
            ? subject is not null && sentence == template.Replace(DomainPlaceholder, subject, StringComparison.Ordinal)
            : sentence == template);
    }
}
