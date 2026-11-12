namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

/// <summary>One request a fake Dynadot received, as the plugin sent it.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Host">The host the request was addressed to.</param>
/// <param name="PathAndQuery">The escaped path and query.</param>
/// <param name="Authorization">The authorization header as sent, scheme and parameter, or an empty text.</param>
/// <param name="Body">The body as text, or an empty text when there was none.</param>
/// <param name="RequestId">The tracking id sent in the request id header, or an empty text when there was none.</param>
/// <param name="Signature">The signature header as sent, or an empty text when there was none.</param>
/// <param name="ContentType">The content type header of the body as sent, or an empty text when there was none.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Host,
    string PathAndQuery,
    string Authorization,
    string Body,
    string RequestId,
    string Signature,
    string ContentType)
{
    /// <summary>The header that carries the tracking id of a call.</summary>
    private const string RequestIdHeader = "X-Request-ID";

    /// <summary>The header that carries the signature of a call.</summary>
    private const string SignatureHeader = "X-Signature";

    /// <summary>Tells whether the path of the request ends with a text.</summary>
    /// <param name="suffix">The end of the path.</param>
    /// <returns>True when the path, without its query, ends with the text.</returns>
    public bool PathEndsWith(string suffix)
    {
        return PathAndQuery.Split('?')[0].EndsWith(suffix, StringComparison.Ordinal);
    }

    /// <summary>Records a request a fake handler received.</summary>
    /// <param name="request">The request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The request as recorded.</returns>
    /// <exception cref="InvalidOperationException">The request has no address.</exception>
    public static async Task<RecordedRequest> ReadAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri ?? throw new InvalidOperationException("The request has no address.");
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
        var authorization = request.Headers.Authorization is { } header
            ? header.Scheme + " " + header.Parameter
            : string.Empty;
        return new RecordedRequest(
            request.Method,
            uri.Host,
            uri.PathAndQuery,
            authorization,
            body,
            HeaderOf(request, RequestIdHeader),
            HeaderOf(request, SignatureHeader),
            request.Content?.Headers.ContentType?.ToString() ?? string.Empty);
    }

    /// <summary>Reads one header of a request.</summary>
    /// <param name="request">The request.</param>
    /// <param name="name">The header name.</param>
    /// <returns>The value, or an empty text when the header is not there.</returns>
    private static string HeaderOf(HttpRequestMessage request, string name)
    {
        return request.Headers.TryGetValues(name, out var values)
            ? values.SingleOrDefault() ?? string.Empty
            : string.Empty;
    }
}
