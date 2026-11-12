using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// Dynadot gave no answer the plugin can act on: it limited the rate, failed, did not answer in time, could not be
/// reached, answered from another address, answered too much, or answered something the API does not document.
/// Whether the call took effect is not known, so the plugin throws and the host retries; every operation reads the
/// state first, so the retry is safe. The message is a fixed phrase that names the operation, the kind, the status
/// and the number the plugin sent as the request id, never the response body, a sentence of Dynadot or the cause of
/// a transport failure.
/// </summary>
internal sealed class DynadotApiException : Exception
{
    /// <summary>The request id to name when the plugin finds the fault itself, not in one answer.</summary>
    public const string NoRequest = "none";

    /// <summary>Initializes a new instance of the <see cref="DynadotApiException"/> class.</summary>
    /// <param name="operation">The name of the operation, one of the documented operation constants.</param>
    /// <param name="kind">Why no usable answer came.</param>
    /// <param name="status">The HTTP status, or null when no answer arrived.</param>
    /// <param name="requestId">The tracking id the plugin sent with the call, so Dynadot's side can be matched.</param>
    public DynadotApiException(string operation, DynadotUnavailableKind kind, int? status, string requestId)
        : base(Describe(operation, kind, status, requestId))
    {
        Kind = kind;
    }

    /// <summary>Gets why no usable answer came.</summary>
    public DynadotUnavailableKind Kind { get; }

    /// <summary>Writes the message.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="status">The status, or null.</param>
    /// <param name="requestId">The tracking id of the call.</param>
    /// <returns>The message.</returns>
    private static string Describe(string operation, DynadotUnavailableKind kind, int? status, string requestId)
    {
        var answered = status is { } code ? $"HTTP {code}" : "no answer";
        return $"Dynadot gave no usable answer to {operation} ({kind}, {answered}) "
            + $"and the result is not known (request {requestId}).";
    }
}
