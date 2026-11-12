using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The one place a failure of Dynadot becomes an outcome of the SDK, so every operation answers the same way.
/// </summary>
internal static class DynadotOutcomes
{
    /// <summary>Gets the SDK's refusal reason for a failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>
    /// The reason. A missing domain is not a refusal and is answered before this is asked, so it maps to the generic
    /// reason only as a last resort. An order that exists already is answered by the operations that place orders
    /// before this is asked, so it maps to the generic reason too, as a last resort.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failure"/> is not a defined value.</exception>
    public static RegistrarRefusalReason ReasonOf(DynadotFailure failure)
    {
        return failure switch
        {
            DynadotFailure.DomainUnavailable => RegistrarRefusalReason.DomainUnavailable,
            DynadotFailure.ContactInvalid => RegistrarRefusalReason.ContactInvalid,
            DynadotFailure.NameserverInvalid => RegistrarRefusalReason.NameserverInvalid,
            DynadotFailure.InsufficientFunds => RegistrarRefusalReason.InsufficientFunds,
            DynadotFailure.AccessDenied => RegistrarRefusalReason.AccessDenied,
            DynadotFailure.NotFound => RegistrarRefusalReason.Other,
            DynadotFailure.OrderExists => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not a Dynadot failure."),
        };
    }

    /// <summary>Answers a value operation that must never answer not found with a refusal.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <returns>A refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Refused<T>(DynadotFailure failure)
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(failure));
    }

    /// <summary>Answers a value operation with what Dynadot refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> ValueFailure<T>(DynadotFailure failure)
        where T : class
    {
        return failure == DynadotFailure.NotFound
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : Refused<T>(failure);
    }

    /// <summary>Answers a change with what Dynadot refused.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> ActionFailure(DynadotFailure failure)
    {
        return failure == DynadotFailure.NotFound
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(failure));
    }

    /// <summary>
    /// Builds the order of a registration or a transfer Dynadot accepted. Whether it is complete is asked later.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The order, still polling, with the domain name as the reference.</returns>
    public static RegistrarOrder Queued(DynadotDomainName domain)
    {
        return new RegistrarOrder(domain.Name, null, true);
    }

    /// <summary>
    /// Answers an order that Dynadot already has for the same work, which may still be carried out: the earlier try of
    /// the operation was queued, or its answer was lost.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <returns><c>AlreadyApplied</c> with the order, still polling, with the domain name as the reference.</returns>
    public static ValueResult<RegistrarOrder, RegistrarRefusalReason> AlreadyQueued(DynadotDomainName domain)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(Queued(domain));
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
