using System.Text.Json;
using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure;

/// <summary>
/// The one JSON setup of the plugin, made of options the framework ships and no converter. Dynadot's names are
/// lower case words joined by underscores and the wire records name their members in PascalCase, so the snake case
/// policy maps one to the other. Names are matched case sensitively and a number must be a JSON number, never a
/// string, so an answer that is not in the documented shape is not read as if it were; a member that is null is not
/// written. A member whose type the documentation does not fix (a flag, a time stamp or an id that the examples show
/// both as a text and as a number) is read as a <see cref="JsonElement"/> and decided in <c>DynadotWireValues</c>.
/// </summary>
internal static class DynadotJson
{
    /// <summary>The serializer options, shared by every read and write.</summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Writes a value as the body of a call.</summary>
    /// <typeparam name="T">The wire type.</typeparam>
    /// <param name="value">The value. It can carry personal data.</param>
    /// <returns>The JSON text.</returns>
    public static string Write<T>(T value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    /// <summary>Reads a body that may or may not be JSON of the expected shape.</summary>
    /// <typeparam name="T">The wire type.</typeparam>
    /// <param name="body">The body as text.</param>
    /// <returns>The value, or null when the body is not JSON of that shape or is the JSON null.</returns>
    public static T? TryRead<T>(string body)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
