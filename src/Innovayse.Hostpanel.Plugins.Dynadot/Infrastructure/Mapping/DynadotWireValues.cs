using System.Globalization;
using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

/// <summary>
/// Decides the members whose type the documentation does not fix. Its examples show a flag as a word and a boolean, a
/// time stamp and an id as a number and as a text, so each is read here from the shape it came in. Anything else is not
/// guessed at: a member that is present and unreadable makes the reader answer that the reply is not what the API
/// documents.
/// </summary>
internal static class DynadotWireValues
{
    /// <summary>The words of the documentation that stand for true, compared without regard to case.</summary>
    private static readonly string[] TrueWords = ["yes", "true"];

    /// <summary>The words of the documentation that stand for false, compared without regard to case.</summary>
    private static readonly string[] FalseWords = ["no", "false"];

    /// <summary>Reads a flag.</summary>
    /// <param name="element">The member, or null when the answer has none.</param>
    /// <param name="value">The flag, or null when the member is absent.</param>
    /// <returns>False when the member is present but is neither a boolean nor one of the words of the flag.</returns>
    public static bool TryFlag(JsonElement? element, out bool? value)
    {
        value = null;
        if (element is not { } member || member.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        switch (member.ValueKind)
        {
            case JsonValueKind.True:
                value = true;
                return true;
            case JsonValueKind.False:
                value = false;
                return true;
            case JsonValueKind.String:
                var text = member.GetString()?.Trim() ?? string.Empty;
                if (TrueWords.Contains(text, StringComparer.OrdinalIgnoreCase))
                {
                    value = true;
                    return true;
                }

                if (FalseWords.Contains(text, StringComparer.OrdinalIgnoreCase))
                {
                    value = false;
                    return true;
                }

                return false;
            default:
                return false;
        }
    }

    /// <summary>Reads a time stamp in milliseconds since 1970.</summary>
    /// <param name="element">The member, or null when the answer has none.</param>
    /// <param name="value">The moment, or null when the member is absent.</param>
    /// <returns>False when the member is present but is not a whole number of milliseconds in range.</returns>
    public static bool TryTimestamp(JsonElement? element, out DateTimeOffset? value)
    {
        value = null;
        if (element is not { } member || member.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        var parsed = TryWholeNumber(member, out var milliseconds);
        if (!parsed || milliseconds < DateTimeOffset.MinValue.ToUnixTimeMilliseconds()
            || milliseconds > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
        {
            return false;
        }

        value = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
        return true;
    }

    /// <summary>Reads an order id, which is a text of digits in the documentation and may come as a number.</summary>
    /// <param name="element">The member, or null when the answer has none.</param>
    /// <returns>The id as a text of digits, or null when the member is absent or not a positive whole number.</returns>
    public static string? OrderId(JsonElement? element)
    {
        if (element is not { } member || !TryWholeNumber(member, out var number) || number <= 0)
        {
            return null;
        }

        return number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads the time to live of a zone, which may come as a number or as a text of digits.</summary>
    /// <param name="element">The member, or null when the answer has none.</param>
    /// <param name="seconds">The seconds, or zero when the member is absent.</param>
    /// <returns>False when the member is present but is not a whole number of seconds that fits.</returns>
    public static bool TryTtl(JsonElement? element, out int seconds)
    {
        seconds = 0;
        if (element is not { } member || member.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (!TryWholeNumber(member, out var number) || number is < 0 or > int.MaxValue)
        {
            return false;
        }

        seconds = (int)number;
        return true;
    }

    /// <summary>Reads a whole number that came as a JSON number or as a text of digits.</summary>
    /// <param name="member">The member.</param>
    /// <param name="number">The number.</param>
    /// <returns>True when the member is a whole number in one of the two shapes.</returns>
    private static bool TryWholeNumber(JsonElement member, out long number)
    {
        number = 0;
        return member.ValueKind switch
        {
            JsonValueKind.Number => member.TryGetInt64(out number),
            JsonValueKind.String => IsDigits(member.GetString())
                && long.TryParse(member.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out number),
            _ => false,
        };
    }

    /// <summary>Tells whether a text is made of ASCII digits only.</summary>
    /// <param name="text">The text, possibly null.</param>
    /// <returns>True for a text of one or more ASCII digits.</returns>
    private static bool IsDigits(string? text)
    {
        return !string.IsNullOrEmpty(text) && text.All(char.IsAsciiDigit);
    }
}
