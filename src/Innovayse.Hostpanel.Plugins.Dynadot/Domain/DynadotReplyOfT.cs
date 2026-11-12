using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>The answer to a call that reads something.</summary>
/// <typeparam name="T">What the call reads.</typeparam>
internal sealed class DynadotReply<T>
    where T : class
{
    /// <summary>What the call read, or null when Dynadot refused.</summary>
    private readonly T? _value;

    /// <summary>Initializes a new instance of the <see cref="DynadotReply{T}"/> class.</summary>
    /// <param name="value">What the call read, or null when it was refused.</param>
    /// <param name="failure">Why Dynadot refused, or null when it answered.</param>
    private DynadotReply(T? value, DynadotFailure? failure)
    {
        _value = value;
        Failure = failure;
    }

    /// <summary>Gets why Dynadot refused, or null when it answered.</summary>
    public DynadotFailure? Failure { get; }

    /// <summary>Gets what the call read. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The call was refused, so it read nothing.</exception>
    public T Value => _value ?? throw new InvalidOperationException("A refused call read nothing.");

    /// <summary>Builds the reply of a call Dynadot answered.</summary>
    /// <param name="value">What it read.</param>
    /// <returns>The reply.</returns>
    public static DynadotReply<T> Answered(T value)
    {
        return new DynadotReply<T>(value, null);
    }

    /// <summary>Builds the reply of a call Dynadot refused.</summary>
    /// <param name="failure">Why it refused.</param>
    /// <returns>The reply.</returns>
    public static DynadotReply<T> Refused(DynadotFailure failure)
    {
        return new DynadotReply<T>(null, failure);
    }
}
