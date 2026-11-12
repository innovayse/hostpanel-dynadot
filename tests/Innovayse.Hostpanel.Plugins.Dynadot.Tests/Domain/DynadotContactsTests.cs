using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>What the plugin checks and fixes about a contact before it sends or compares it.</summary>
public sealed class DynadotContactsTests
{
    /// <summary>A contact with every field Dynadot needs is complete, with or without a state.</summary>
    [Fact]
    public void IsComplete_FullContact_IsTrue()
    {
        Assert.True(DynadotContacts.IsComplete(DynadotHarness.Contact()));
        Assert.True(DynadotContacts.IsComplete(DynadotHarness.Contact() with { State = string.Empty }));
    }

    /// <summary>A missing field, a phone number outside registry form or a bad country makes it incomplete.</summary>
    [Fact]
    public void IsComplete_MissingOrMalformedField_IsFalse()
    {
        var contact = DynadotHarness.Contact();

        Assert.False(DynadotContacts.IsComplete(contact with { FirstName = " " }));
        Assert.False(DynadotContacts.IsComplete(contact with { LastName = string.Empty }));
        Assert.False(DynadotContacts.IsComplete(contact with { Email = string.Empty }));
        Assert.False(DynadotContacts.IsComplete(contact with { Address1 = string.Empty }));
        Assert.False(DynadotContacts.IsComplete(contact with { City = string.Empty }));
        Assert.False(DynadotContacts.IsComplete(contact with { PostalCode = string.Empty }));
        Assert.False(DynadotContacts.IsComplete(contact with { Phone = "5550100123" }));
        Assert.False(DynadotContacts.IsComplete(contact with { Country = "USA" }));
        Assert.False(DynadotContacts.IsComplete(contact with { Country = "U1" }));
    }

    /// <summary>Normalizing trims the texts, drops empty optional lines and upper cases the country.</summary>
    [Fact]
    public void Normalize_PutsTheContactInOneForm()
    {
        var contact = DynadotHarness.Contact() with
        {
            FirstName = " Jane ",
            Organization = "  ",
            Address2 = string.Empty,
            Country = "us",
        };

        var normalized = DynadotContacts.Normalize(contact);

        Assert.Equal("Jane", normalized.FirstName);
        Assert.Null(normalized.Organization);
        Assert.Null(normalized.Address2);
        Assert.Equal("US", normalized.Country);
    }

    /// <summary>Two contacts are the same when the joined name and the other fields agree.</summary>
    [Fact]
    public void Same_NameSplitAtAnotherSpace_IsTheSame()
    {
        var split1 = DynadotHarness.Contact() with { FirstName = "Mary Ann", LastName = "Lee" };
        var split2 = DynadotHarness.Contact() with { FirstName = "Mary", LastName = "Ann Lee" };
        var first = DynadotContacts.Normalize(split1);
        var second = DynadotContacts.Normalize(split2);

        Assert.True(DynadotContacts.Same(first, second));
        Assert.False(DynadotContacts.Same(first, second with { City = "Shelbyville" }));
        Assert.Equal("Mary Ann Lee", DynadotContacts.FullName(first));
    }

    /// <summary>A contact prints without its personal data.</summary>
    [Fact]
    public void Contact_ToString_HidesPersonalData()
    {
        var text = DynadotHarness.Contact().ToString();

        Assert.DoesNotContain("jane.doe@example.test", text, StringComparison.Ordinal);
        Assert.DoesNotContain("5550100123", text, StringComparison.Ordinal);
    }
}
