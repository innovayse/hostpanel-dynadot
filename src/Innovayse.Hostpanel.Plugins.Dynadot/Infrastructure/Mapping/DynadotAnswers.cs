using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>
/// Reads the body of a successful answer. A success counts only when the body has the documented shape and repeats the
/// HTTP status in its code, so a page from a proxy, an answer of another API or a half answer is never taken for a
/// confirmation; whatever else comes back is a reply the plugin does not trust and it throws.
/// </summary>
internal static class DynadotAnswers
{
    /// <summary>Confirms a successful answer that carries no data.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer, whose status is a success status.</param>
    /// <exception cref="DynadotApiException">The body is not the documented shape or its code differs.</exception>
    public static void Confirm(DynadotCall call, DynadotHttpReply reply)
    {
        var wire = DynadotJson.TryRead<DynadotStatusWire>(reply.Body);
        if (wire?.Code != (int)reply.Status)
        {
            throw Unexpected(call, reply);
        }
    }

    /// <summary>Reads the data of a successful answer.</summary>
    /// <typeparam name="T">The wire type of the data.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer, whose status is a success status.</param>
    /// <returns>The data.</returns>
    /// <exception cref="DynadotApiException">
    /// The body is not the documented shape, its code differs from the status, or it holds no data.
    /// </exception>
    public static T Data<T>(DynadotCall call, DynadotHttpReply reply)
        where T : class
    {
        var wire = DynadotJson.TryRead<DynadotEnvelopeWire<T>>(reply.Body);
        return wire is { Data: { } data } && wire.Code == (int)reply.Status ? data : throw Unexpected(call, reply);
    }

    /// <summary>Builds the exception for an answer that is not what the API documents.</summary>
    /// <param name="call">The call.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The exception to throw.</returns>
    public static DynadotApiException Unexpected(DynadotCall call, DynadotHttpReply reply)
    {
        return new DynadotApiException(
            call.Operation,
            DynadotUnavailableKind.Unexpected,
            (int)reply.Status,
            reply.RequestId);
    }
}
