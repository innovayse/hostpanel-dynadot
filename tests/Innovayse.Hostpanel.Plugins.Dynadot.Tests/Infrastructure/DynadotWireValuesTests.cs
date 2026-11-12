using System.Text.Json;
using Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Mapping;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Infrastructure;

/// <summary>The members whose type the documentation does not fix are read from the shapes its examples show.</summary>
public sealed class DynadotWireValuesTests
{
    /// <summary>Parses a JSON text into an element.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The element.</returns>
    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    /// <summary>A flag is read from a boolean and from the two words the documentation's examples show.</summary>
    /// <param name="json">The member.</param>
    /// <param name="expected">The flag.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("\"Yes\"", true)]
    [InlineData("\"No\"", false)]
    public void TryFlag_ReadsBooleansAndTheDocumentedWords(string json, bool expected)
    {
        Assert.True(DynadotWireValues.TryFlag(Element(json), out var value));
        Assert.Equal(expected, value);
    }

    /// <summary>A flag word is compared exactly: another case, blanks or another word is not a flag.</summary>
    /// <param name="json">The member, a string that is not exactly the word Yes or the word No.</param>
    [Theory]
    [InlineData("\"yes\"")]
    [InlineData("\"YES\"")]
    [InlineData("\"no\"")]
    [InlineData("\"NO\"")]
    [InlineData("\" Yes\"")]
    [InlineData("\"No \"")]
    [InlineData("\"true\"")]
    [InlineData("\"False\"")]
    [InlineData("\"\"")]
    public void TryFlag_AnyOtherSpellingOfAWord_IsRefused(string json)
    {
        Assert.False(DynadotWireValues.TryFlag(Element(json), out var value));
        Assert.Null(value);
    }

    /// <summary>An absent flag is no flag, and a flag that is present but unreadable is refused.</summary>
    [Fact]
    public void TryFlag_AbsentIsNull_AndUnreadableIsRefused()
    {
        Assert.True(DynadotWireValues.TryFlag(null, out var absent));
        Assert.Null(absent);
        Assert.True(DynadotWireValues.TryFlag(Element("null"), out var empty));
        Assert.Null(empty);
        Assert.False(DynadotWireValues.TryFlag(Element("\"maybe\""), out _));
        Assert.False(DynadotWireValues.TryFlag(Element("1"), out _));
        Assert.False(DynadotWireValues.TryFlag(Element("[]"), out _));
    }

    /// <summary>A time stamp is read from a number and from a text of digits, in milliseconds.</summary>
    /// <param name="json">The member.</param>
    [Theory]
    [InlineData("1800000000000")]
    [InlineData("\"1800000000000\"")]
    public void TryTimestamp_ReadsNumbersAndDigitTexts(string json)
    {
        Assert.True(DynadotWireValues.TryTimestamp(Element(json), out var moment));
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1800000000000), moment);
    }

    /// <summary>An absent time stamp is none, and a fractional, signed, huge or textual one is refused.</summary>
    [Fact]
    public void TryTimestamp_AbsentIsNull_AndOddShapesAreRefused()
    {
        Assert.True(DynadotWireValues.TryTimestamp(null, out var absent));
        Assert.Null(absent);
        Assert.False(DynadotWireValues.TryTimestamp(Element("1.5"), out _));
        Assert.False(DynadotWireValues.TryTimestamp(Element("\"-5\""), out _));
        Assert.False(DynadotWireValues.TryTimestamp(Element("\"soon\""), out _));
        Assert.False(DynadotWireValues.TryTimestamp(Element("9999999999999999"), out _));
        Assert.False(DynadotWireValues.TryTimestamp(Element("true"), out _));
    }

    /// <summary>An order id is read from a text of digits and from a number, and nothing else is an id.</summary>
    [Fact]
    public void OrderId_ReadsDigitsOnly()
    {
        Assert.Equal("234", DynadotWireValues.OrderId(Element("\"234\"")));
        Assert.Equal("234", DynadotWireValues.OrderId(Element("234")));
        Assert.Null(DynadotWireValues.OrderId(null));
        Assert.Null(DynadotWireValues.OrderId(Element("0")));
        Assert.Null(DynadotWireValues.OrderId(Element("\"../1\"")));
        Assert.Null(DynadotWireValues.OrderId(Element("\"1e3\"")));
        Assert.Null(DynadotWireValues.OrderId(Element("\"\"")));
    }

    /// <summary>The time to live of a zone is read from a number or a text, and absent means zero.</summary>
    [Fact]
    public void TryTtl_ReadsSecondsAndRefusesOddShapes()
    {
        Assert.True(DynadotWireValues.TryTtl(Element("\"300\""), out var text));
        Assert.Equal(300, text);
        Assert.True(DynadotWireValues.TryTtl(Element("600"), out var number));
        Assert.Equal(600, number);
        Assert.True(DynadotWireValues.TryTtl(null, out var absent));
        Assert.Equal(0, absent);
        Assert.False(DynadotWireValues.TryTtl(Element("\"fast\""), out _));
        Assert.False(DynadotWireValues.TryTtl(Element("-1"), out _));
        Assert.False(DynadotWireValues.TryTtl(Element("99999999999"), out _));
    }
}
