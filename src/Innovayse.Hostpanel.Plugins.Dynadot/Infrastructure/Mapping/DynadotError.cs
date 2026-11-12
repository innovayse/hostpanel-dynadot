using System.Net;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>The parts of a refusing answer the plugin may act on.</summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Description">
/// The sentence Dynadot gave, exactly as it came, or null when there is none or it is not shaped like a sentence of
/// the API. It is only compared with the sentences of the documentation.
/// </param>
internal sealed record DynadotError(HttpStatusCode Status, string? Description)
{
    /// <summary>Prints the record without its sentence, which can name a domain.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Status = ").Append((int)Status);
        return true;
    }
}
