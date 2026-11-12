using System.Security.Cryptography;
using System.Text;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;

/// <summary>
/// Signs a call the way the Dynadot documentation describes: the base64 text of an HMAC-SHA256, keyed with the API
/// secret, of the key, the path with its query, the request id and the body, each on a line of its own. The secret is
/// only the key of the signature and is never sent.
/// </summary>
internal static class DynadotSignature
{
    /// <summary>The separator the documentation puts between the signed parts.</summary>
    private const string Separator = "\n";

    /// <summary>Signs a call.</summary>
    /// <param name="connection">The account whose key and secret are used.</param>
    /// <param name="pathAndQuery">The path and the query exactly as they are sent.</param>
    /// <param name="requestId">The request id sent in the header, or an empty text.</param>
    /// <param name="body">The body exactly as it is sent, or an empty text for a call without one.</param>
    /// <returns>The signature, base64 encoded.</returns>
    public static string Sign(DynadotConnection connection, string pathAndQuery, string requestId, string body)
    {
        var text = connection.Key + Separator + pathAndQuery + Separator + requestId + Separator + body;
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(connection.Secret), Encoding.UTF8.GetBytes(text));
        return Convert.ToBase64String(hash);
    }
}
