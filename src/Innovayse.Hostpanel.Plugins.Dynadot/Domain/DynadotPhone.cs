using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// A phone number split into the country calling code and the number, as Dynadot asks for them in two fields. The host
/// stores the number in the registry (EPP) form <c>+cc.number</c>, which is the only form the plugin can split without
/// guessing where the country code ends. The number is personal data, so the generated <c>ToString</c> prints it
/// masked.
/// </summary>
internal sealed record DynadotPhone
{
    /// <summary>The character a number in registry form starts with.</summary>
    private const char CountryCodeMarker = '+';

    /// <summary>The character between the country code and the number.</summary>
    private const char Separator = '.';

    /// <summary>The most digits a country calling code has.</summary>
    private const int MaxCountryCodeDigits = 3;

    /// <summary>The fewest digits a subscriber number has.</summary>
    private const int MinNumberDigits = 4;

    /// <summary>The most digits a subscriber number has.</summary>
    private const int MaxNumberDigits = 15;

    /// <summary>The number of parts of a number in registry form: the country code and the subscriber number.</summary>
    private const int PartCount = 2;

    /// <summary>Initializes a new instance of the <see cref="DynadotPhone"/> class.</summary>
    /// <param name="countryCode">The country calling code, digits only, without the plus sign.</param>
    /// <param name="number">The subscriber number, digits only.</param>
    private DynadotPhone(string countryCode, string number)
    {
        CountryCode = countryCode;
        Number = number;
    }

    /// <summary>Gets the country calling code, digits only, without the plus sign.</summary>
    public string CountryCode { get; }

    /// <summary>Gets the subscriber number, digits only.</summary>
    public string Number { get; }

    /// <summary>Reads a phone number in registry form.</summary>
    /// <param name="text">The number as the host stores it, for example <c>+1.5550100</c>; may be null.</param>
    /// <returns>The number, or null when the text is not in registry form.</returns>
    public static DynadotPhone? TryParse(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed[0] != CountryCodeMarker)
        {
            return null;
        }

        var parts = trimmed[1..].Split(Separator);
        var wellFormed = parts.Length == PartCount
            && IsDigits(parts[0], DynadotLimits.MinLength, MaxCountryCodeDigits)
            && IsDigits(parts[1], MinNumberDigits, MaxNumberDigits);
        return wellFormed ? new DynadotPhone(parts[0], parts[1]) : null;
    }

    /// <summary>Writes the number in registry form.</summary>
    /// <returns>The number as <c>+cc.number</c>.</returns>
    public string Format()
    {
        return CountryCodeMarker + CountryCode + Separator + Number;
    }

    /// <summary>Tells whether a text is made of ASCII digits only and has a length in a range.</summary>
    /// <param name="text">The text.</param>
    /// <param name="minimum">The fewest digits allowed.</param>
    /// <param name="maximum">The most digits allowed.</param>
    /// <returns>True when every character is a digit and the length is in the range.</returns>
    private static bool IsDigits(string text, int minimum, int maximum)
    {
        return text.Length >= minimum && text.Length <= maximum && text.All(char.IsAsciiDigit);
    }

    /// <summary>Prints the number without its secret part, so the generated ToString never reveals it.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("CountryCode = ").Append(CountryCode);
        builder.Append(", Number = ").Append(SecretMask.Text);
        return true;
    }
}
