using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>Domain names are checked and put in the lower case ASCII form Dynadot asks for.</summary>
public sealed class DynadotDomainNameTests
{
    /// <summary>A name is put in lower case without a trailing dot, and the top level domain is split off.</summary>
    [Fact]
    public void TryParse_ValidName_IsLowerCasedAndSplit()
    {
        var name = DynadotDomainName.TryParse(" Example.CO.uk. ");

        Assert.NotNull(name);
        Assert.Equal("example.co.uk", name.Name);
        Assert.Equal("co.uk", name.Tld);
    }

    /// <summary>A name that could change the path, add a query or is not ASCII is refused.</summary>
    /// <param name="text">The text the host sent.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("com")]
    [InlineData("a..com")]
    [InlineData(".com")]
    [InlineData("-a.com")]
    [InlineData("a-.com")]
    [InlineData("a b.com")]
    [InlineData("a_b.com")]
    [InlineData("a.com/records")]
    [InlineData("a.com?x=1")]
    [InlineData("a.com#x")]
    [InlineData("a%2Ecom")]
    public void TryParse_UnsafeOrMalformedName_IsRefused(string? text)
    {
        Assert.Null(DynadotDomainName.TryParse(text));
    }

    /// <summary>A label of 64 characters is one too long; 63 is the most.</summary>
    [Fact]
    public void TryParse_LabelLength_IsBoundedAtSixtyThree()
    {
        Assert.NotNull(DynadotDomainName.TryParse(new string('a', 63) + ".com"));
        Assert.Null(DynadotDomainName.TryParse(new string('a', 64) + ".com"));
    }
}
