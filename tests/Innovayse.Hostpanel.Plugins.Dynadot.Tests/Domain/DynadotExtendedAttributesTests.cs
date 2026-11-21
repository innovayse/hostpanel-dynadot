using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>What the plugin does with the registry attributes of an order, which Dynadot has no place for.</summary>
public sealed class DynadotExtendedAttributesTests
{
    /// <summary>An order without attributes loses nothing, so it can be sent.</summary>
    [Fact]
    public void CanBeSent_NoAttributes_IsTrue()
    {
        Assert.True(DynadotExtendedAttributes.CanBeSent(new Dictionary<string, string>()));
    }

    /// <summary>An order with any attribute would lose it, so it cannot be sent.</summary>
    [Fact]
    public void CanBeSent_AnAttribute_IsFalse()
    {
        var attributes = new Dictionary<string, string> { ["company_number"] = "12345" };

        Assert.False(DynadotExtendedAttributes.CanBeSent(attributes));
    }
}
