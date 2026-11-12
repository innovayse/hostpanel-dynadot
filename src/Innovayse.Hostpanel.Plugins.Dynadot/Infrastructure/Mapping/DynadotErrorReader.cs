using System.Net;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>
/// Reads the parts of a refusing answer the plugin may act on. The message of the status is never read, and a sentence
/// of an unexpected size is dropped, so nothing that echoes the caller can reach a decision or a log line.
/// </summary>
internal static class DynadotErrorReader
{
    /// <summary>The longest sentence the plugin accepts, in characters; the documented ones are shorter.</summary>
    private const int MaxDescriptionLength = 300;

    /// <summary>Reads a refusing answer.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The body as text; it may be anything when the answer is not Dynadot's.</param>
    /// <returns>The status and the sentence when the body has one of a sensible size.</returns>
    public static DynadotError Read(HttpStatusCode status, string body)
    {
        var description = DynadotJson.TryRead<DynadotStatusWire>(body)?.Error?.Description?.Trim();
        var usable = description is { Length: >= DynadotLimits.MinLength and <= MaxDescriptionLength };
        return new DynadotError(status, usable ? description : null);
    }
}
