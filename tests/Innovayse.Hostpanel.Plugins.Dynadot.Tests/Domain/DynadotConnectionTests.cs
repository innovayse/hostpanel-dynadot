using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>The account is checked once, and the live API and the sandbox are never mixed.</summary>
public sealed class DynadotConnectionTests
{
    /// <summary>A key and a secret with the default address give the live API, or the sandbox in test mode.</summary>
    [Fact]
    public void TryCreate_KeyAndSecret_PicksTheHostOfTheMode()
    {
        var live = DynadotConnection.TryCreate(new RegistrarConnection("key-1", "secret-1", null, null, false));
        var sandbox = DynadotConnection.TryCreate(new RegistrarConnection("key-1", "secret-1", null, null, true));

        Assert.Equal("api.dynadot.com", live?.BaseUri.Host);
        Assert.Equal("api-sandbox.dynadot.com", sandbox?.BaseUri.Host);
        Assert.Equal(443, live?.BaseUri.Port);
    }

    /// <summary>A missing or unsafe key or secret refuses the account.</summary>
    /// <param name="key">The key.</param>
    /// <param name="secret">The secret.</param>
    [Theory]
    [InlineData(null, "secret")]
    [InlineData("key", null)]
    [InlineData("", "secret")]
    [InlineData("key", "  ")]
    [InlineData("ke y", "secret")]
    [InlineData("key\r\nX-Other: 1", "secret")]
    public void TryCreate_BadCredential_IsRefused(string? key, string? secret)
    {
        Assert.Null(DynadotConnection.TryCreate(new RegistrarConnection(key, secret, null, null, false)));
    }

    /// <summary>A saved address is accepted only when it is the plain https address of the mode's own host.</summary>
    /// <param name="address">The saved address.</param>
    /// <param name="testMode">The test mode.</param>
    /// <param name="accepted">Whether the account is usable.</param>
    [Theory]
    [InlineData("https://api.dynadot.com", false, true)]
    [InlineData("https://api.dynadot.com/", false, true)]
    [InlineData("https://api-sandbox.dynadot.com", true, true)]
    [InlineData("https://api-sandbox.dynadot.com", false, false)]
    [InlineData("https://api.dynadot.com", true, false)]
    [InlineData("http://api.dynadot.com", false, false)]
    [InlineData("https://api.dynadot.com:8443", false, false)]
    [InlineData("https://api.dynadot.com/restful", false, false)]
    [InlineData("https://user@api.dynadot.com", false, false)]
    [InlineData("https://api.dynadot.com.example.net", false, false)]
    public void TryCreate_SavedAddress_MustBeTheHostOfTheMode(string address, bool testMode, bool accepted)
    {
        var saved = new RegistrarConnection("key-1", "secret-1", address, null, testMode);
        var connection = DynadotConnection.TryCreate(saved);

        Assert.Equal(accepted, connection is not null);
    }

    /// <summary>The printed account shows neither the key nor the secret.</summary>
    [Fact]
    public void ToString_HidesTheKeyAndTheSecret()
    {
        var connection = DynadotConnection.TryCreate(new RegistrarConnection("key-1", "secret-1", null, null, false));

        var text = connection?.ToString() ?? string.Empty;

        Assert.DoesNotContain("key-1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-1", text, StringComparison.Ordinal);
    }
}
