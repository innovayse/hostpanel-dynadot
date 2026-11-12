using System.Text;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;

/// <summary>One call to Dynadot, ready to be sent.</summary>
/// <param name="Operation">The name of the operation, one of the documented operation constants.</param>
/// <param name="Method">The HTTP method.</param>
/// <param name="PathAndQuery">The escaped path and query, starting with a slash. The signature covers it.</param>
/// <param name="Subject">
/// The checked domain name the call is about, or null for a call that is not about one domain. Dynadot's own sentences
/// name the domain, so the refusal of a call is compared with the sentence the documentation gives for this subject.
/// </param>
/// <param name="Signed">
/// Whether the documentation says the call needs the signature header. Only those calls are signed, so a call is never
/// sent with more than its documentation asks for.
/// </param>
/// <param name="JsonBody">The JSON body, or null for a call without one. It can carry personal data.</param>
internal sealed record DynadotCall(
    string Operation,
    HttpMethod Method,
    string PathAndQuery,
    string? Subject,
    bool Signed,
    string? JsonBody = null)
{
    /// <summary>Prints the record without its path, subject and body, which carry a domain and personal data.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Operation = ").Append(Operation);
        builder.Append(", Method = ").Append(Method);
        builder.Append(", Signed = ").Append(Signed);
        return true;
    }
}
