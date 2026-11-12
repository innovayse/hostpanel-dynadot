using System.Net;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>
/// The one place that turns a refused call into a <see cref="DynadotFailure"/>. Only the statuses the documentation
/// gives for a refusal (400, 401, 402, 403, 404 and 409) are classified, and where the status alone is not enough the
/// answer is compared, whole and exactly, with a sentence the documentation gives. A refusal in any other status, a
/// 404 with a sentence that is not documented, and the two sentences that say an earlier order of the same work is
/// still being carried out, are not refusals the plugin can act on and are left unclassified, so the caller throws.
/// </summary>
internal static class DynadotFailures
{
    /// <summary>The placeholder the documentation writes where a sentence names the domain.</summary>
    private const string DomainPlaceholder = "[domain_name]";

    /// <summary>The start of the 400 sentence that says another command for the same name is still running.</summary>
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
        "Can not find the order item in the order.",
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
    /// refusal, a 404 whose sentence is not documented, or a sentence that says an earlier order is still running.
    /// </returns>
    public static DynadotFailure? Classify(DynadotError error, string? subject)
    {
        var sentence = error.Description;
        if (sentence is not null && IsBusy(sentence))
        {
            return null;
        }

        return error.Status switch
        {
            HttpStatusCode.Unauthorized => DynadotFailure.AccessDenied,
            HttpStatusCode.PaymentRequired => DynadotFailure.InsufficientFunds,
            HttpStatusCode.Forbidden => Matches(AccountForbidden, sentence, null)
                ? DynadotFailure.AccessDenied
                : DynadotFailure.StateConflict,
            HttpStatusCode.NotFound => ClassifyAbsence(sentence, subject),
            HttpStatusCode.Conflict => Matches(NotRegistrable, sentence, null)
                ? DynadotFailure.DomainUnavailable
                : DynadotFailure.StateConflict,
            HttpStatusCode.BadRequest => ClassifyRejection(sentence),
            _ => null,
        };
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

    /// <summary>Decides what a 400 means.</summary>
    /// <param name="sentence">The sentence, or null.</param>
    /// <returns>A contact or nameserver failure for a documented sentence, otherwise an invalid request.</returns>
    private static DynadotFailure ClassifyRejection(string? sentence)
    {
        if (Matches(ContactRejected, sentence, null))
        {
            return DynadotFailure.ContactInvalid;
        }

        return Matches(NameserverRejected, sentence, null)
            ? DynadotFailure.NameserverInvalid
            : DynadotFailure.InvalidRequest;
    }

    /// <summary>Tells whether a sentence says that an earlier order of the same work may still be running.</summary>
    /// <param name="sentence">The sentence.</param>
    /// <returns>True for the order exists sentence and for the sentence that starts with the busy words.</returns>
    private static bool IsBusy(string sentence)
    {
        return sentence == OrderExists || sentence.StartsWith(BusyPrefix, StringComparison.Ordinal);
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
