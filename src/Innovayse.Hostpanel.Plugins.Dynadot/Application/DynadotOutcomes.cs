using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The one place a failure of Dynadot becomes an outcome of the SDK, so every operation answers the same way.
/// </summary>
internal static class DynadotOutcomes
{
    /// <summary>Gets the SDK's refusal reason for a failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">
    /// What a rejected request body means for the operation that sent it, because Dynadot's error does not always say.
    /// </param>
    /// <returns>
    /// The reason. A missing domain is not a refusal and is answered before this is asked, so it maps to the generic
    /// reason only as a last resort. A state that does not allow the operation has no reason of its own in the
    /// contract, so it is the generic reason too.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failure"/> is not a defined value.</exception>
    public static RegistrarRefusalReason ReasonOf(DynadotFailure failure, RegistrarRefusalReason whenInvalid)
    {
        return failure switch
        {
            DynadotFailure.DomainUnavailable => RegistrarRefusalReason.DomainUnavailable,
            DynadotFailure.ContactInvalid => RegistrarRefusalReason.ContactInvalid,
            DynadotFailure.NameserverInvalid => RegistrarRefusalReason.NameserverInvalid,
            DynadotFailure.InsufficientFunds => RegistrarRefusalReason.InsufficientFunds,
            DynadotFailure.AccessDenied => RegistrarRefusalReason.AccessDenied,
            DynadotFailure.InvalidRequest => whenInvalid,
            DynadotFailure.NotFound => RegistrarRefusalReason.Other,
            DynadotFailure.StateConflict => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not a Dynadot failure."),
        };
    }

    /// <summary>Answers a value operation that must never answer not found with a refusal.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request body means for the operation.</param>
    /// <returns>A refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Refused<T>(
        DynadotFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a value operation with what Dynadot refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request body means for the operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> ValueFailure<T>(
        DynadotFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return failure == DynadotFailure.NotFound
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : Refused<T>(failure, whenInvalid);
    }

    /// <summary>Answers a change with what Dynadot refused.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a rejected request body means for the operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> ActionFailure(
        DynadotFailure failure,
        RegistrarRefusalReason whenInvalid)
    {
        return failure == DynadotFailure.NotFound
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a value operation of an account that is not configured.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <returns>A refusal for access.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.AccessDenied);
    }
}
