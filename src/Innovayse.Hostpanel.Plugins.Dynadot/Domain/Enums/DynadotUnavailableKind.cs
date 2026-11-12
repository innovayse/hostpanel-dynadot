namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>
/// Why Dynadot gave no answer the plugin can act on. Whether the call took effect is not known in any of these cases.
/// The values start at 1 and are written down because tests and logs name them.
/// </summary>
internal enum DynadotUnavailableKind
{
    /// <summary>Dynadot limited the rate of the calls (429).</summary>
    RateLimited = 1,

    /// <summary>Dynadot failed to serve the call (5xx).</summary>
    ServerError = 2,

    /// <summary>The transport could not reach Dynadot, or the connection broke while the answer was read.</summary>
    Unreachable = 3,

    /// <summary>The answer did not finish before the deadline.</summary>
    TimedOut = 4,

    /// <summary>The answer is longer than the plugin reads, as announced or as it arrived.</summary>
    TooLarge = 5,

    /// <summary>The answer came from an address other than the one that was called, as after a redirect.</summary>
    RedirectedAway = 6,

    /// <summary>
    /// The answer is not what the API documents: not JSON of the documented shape, a status or a sentence the plugin
    /// cannot act on, a word outside the documented ones, or a confirmation without the member that proves the work.
    /// </summary>
    Unexpected = 7,

    /// <summary>
    /// Dynadot is still carrying out an earlier command for the same name. Nothing was refused, and the call can be
    /// repeated once that command ends.
    /// </summary>
    Busy = 8,

    /// <summary>
    /// The plugin did its part but a step that follows was refused, so the work is not complete: the domain is
    /// registered and its renewal setting was not applied. Repeating the operation finds the domain and finishes it.
    /// </summary>
    Incomplete = 9,
}
