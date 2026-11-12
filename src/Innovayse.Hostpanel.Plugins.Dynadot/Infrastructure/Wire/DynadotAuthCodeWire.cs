using System.Text;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The data of the answer to a read of the authorization code of a domain.</summary>
/// <param name="AuthCode">The code. Secret: printed masked.</param>
internal sealed record DynadotAuthCodeWire(string? AuthCode)
{
    /// <summary>Prints the record without its code, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("AuthCode = ").Append(AuthCode is null ? "null" : DynadotMask.Text);
        return true;
    }
}
