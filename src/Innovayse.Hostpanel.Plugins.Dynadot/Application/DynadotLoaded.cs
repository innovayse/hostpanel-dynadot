using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// What an operation reads from Dynadot before it changes anything: the checked account, the checked domain name and
/// what the account holds for it, or the failure that stopped the read. The failure and the value are taken from the
/// <see cref="DynadotReply{T}"/> it wraps, so that shape is written once.
/// </summary>
/// <typeparam name="T">What was read.</typeparam>
internal sealed class DynadotLoaded<T>
    where T : class
{
    /// <summary>The checked account, or null when the read failed.</summary>
    private readonly DynadotConnection? _connection;

    /// <summary>The checked domain name, or null when the read failed.</summary>
    private readonly DynadotDomainName? _name;

    /// <summary>What Dynadot answered, or why the read was refused.</summary>
    private readonly DynadotReply<T> _reply;

    /// <summary>Initializes a new instance of the <see cref="DynadotLoaded{T}"/> class.</summary>
    /// <param name="connection">The checked account, or null.</param>
    /// <param name="name">The checked domain name, or null.</param>
    /// <param name="reply">What Dynadot answered, or why the read was refused.</param>
    private DynadotLoaded(DynadotConnection? connection, DynadotDomainName? name, DynadotReply<T> reply)
    {
        _connection = connection;
        _name = name;
        _reply = reply;
    }

    /// <summary>Gets why the read failed, or null when it worked.</summary>
    public DynadotFailure? Failure => _reply.Failure;

    /// <summary>Gets the checked account. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public DynadotConnection Connection => _connection ?? throw NothingLoaded();

    /// <summary>Gets the checked domain name. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public DynadotDomainName Name => _name ?? throw NothingLoaded();

    /// <summary>Gets what was read. Ask only after <see cref="Failure"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The read failed.</exception>
    public T Value => _reply.Value;

    /// <summary>Builds the result of a read that worked.</summary>
    /// <param name="connection">The checked account.</param>
    /// <param name="name">The checked domain name.</param>
    /// <param name="value">What was read.</param>
    /// <returns>The result.</returns>
    public static DynadotLoaded<T> Found(DynadotConnection connection, DynadotDomainName name, T value)
    {
        return new DynadotLoaded<T>(connection, name, DynadotReply<T>.Answered(value));
    }

    /// <summary>Builds the result of a read that failed.</summary>
    /// <param name="failure">Why it failed.</param>
    /// <returns>The result.</returns>
    public static DynadotLoaded<T> Failed(DynadotFailure failure)
    {
        return new DynadotLoaded<T>(null, null, DynadotReply<T>.Refused(failure));
    }

    /// <summary>Builds the exception for a member asked of a result that holds nothing.</summary>
    /// <returns>The exception.</returns>
    private static InvalidOperationException NothingLoaded()
    {
        return new InvalidOperationException("The read failed, so there is nothing loaded.");
    }
}
