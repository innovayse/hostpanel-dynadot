using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>Reading phone numbers in registry form.</summary>
public sealed class DynadotPhoneTests
{
    /// <summary>A number in registry form is split into the country code and the number, and written back.</summary>
    [Fact]
    public void TryParse_SplitsRegistryForm()
    {
        var phone = DynadotPhone.TryParse(" +374.77000000 ");

        Assert.NotNull(phone);
        Assert.Equal("374", phone.CountryCode);
        Assert.Equal("77000000", phone.Number);
        Assert.Equal("+374.77000000", phone.Format());
    }

    /// <summary>A number that is not in registry form is not guessed at.</summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("5550100")]
    [InlineData("+15550100")]
    [InlineData("+1.555")]
    [InlineData("+1234.5550100")]
    [InlineData("+1.555-0100")]
    [InlineData("+1.2.5550100")]
    public void TryParse_RejectsOtherForms(string? text)
    {
        Assert.Null(DynadotPhone.TryParse(text));
    }

    /// <summary>The number is personal data, so the printed form masks it and keeps the country code.</summary>
    [Fact]
    public void ToString_MasksTheNumber()
    {
        var text = DynadotPhone.TryParse("+374.77000000")?.ToString() ?? string.Empty;

        Assert.DoesNotContain("77000000", text, StringComparison.Ordinal);
        Assert.Contains("374", text, StringComparison.Ordinal);
    }
}
