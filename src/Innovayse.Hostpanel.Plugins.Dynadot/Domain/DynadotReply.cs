using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>The answer to a call that changes something and answers nothing else.</summary>
internal sealed class DynadotReply
{
    /// <summary>The reply of a change Dynadot accepted.</summary>
    public static readonly DynadotReply Accepted = new(null);

    /// <summary>Initializes a new instance of the <see cref="DynadotReply"/> class.</summary>
    /// <param name="failure">Why Dynadot refused, or null when it accepted.</param>
    private DynadotReply(DynadotFailure? failure)
    {
        Failure = failure;
    }

    /// <summary>Gets why Dynadot refused, or null when it accepted.</summary>
    public DynadotFailure? Failure { get; }

    /// <summary>Builds the reply of a change Dynadot refused.</summary>
    /// <param name="failure">Why it refused.</param>
    /// <returns>The reply.</returns>
    public static DynadotReply Refused(DynadotFailure failure)
    {
        return new DynadotReply(failure);
    }
}
