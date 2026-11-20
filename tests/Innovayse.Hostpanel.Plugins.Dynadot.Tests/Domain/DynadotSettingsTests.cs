using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Domain;

/// <summary>The saved settings become the connection the host would have handed over.</summary>
public sealed class DynadotSettingsTests
{
    /// <summary>Builds a reader over a few saved settings.</summary>
    /// <param name="saved">The saved settings by key.</param>
    /// <returns>A reader that answers null for a setting that is not saved.</returns>
    private static Func<string, string?> Reader(Dictionary<string, string> saved)
    {
        return key => saved.GetValueOrDefault(key);
    }

    /// <summary>The key, the secret and the switch are read from their own keys, and nothing else is set.</summary>
    [Fact]
    public void ToConnection_SavedSettings_FillsTheConnection()
    {
        var connection = DynadotSettings.ToConnection(Reader(new Dictionary<string, string>
        {
            [DynadotSettings.ApiKeyKey] = "key-1",
            [DynadotSettings.ApiSecretKey] = "secret-1",
            [DynadotSettings.TestModeKey] = "true",
        }));

        Assert.Equal("key-1", connection.AccountName);
        Assert.Equal("secret-1", connection.ApiKey);
        Assert.True(connection.TestMode);
        Assert.Null(connection.ApiUrl);
        Assert.Null(connection.ClientIp);
    }

    /// <summary>A setting that is not saved is null, and the sandbox is off.</summary>
    [Fact]
    public void ToConnection_NothingSaved_IsEmptyAndLive()
    {
        var connection = DynadotSettings.ToConnection(Reader(new Dictionary<string, string>()));

        Assert.Null(connection.AccountName);
        Assert.Null(connection.ApiKey);
        Assert.False(connection.TestMode);
    }

    /// <summary>The switch is on for the word true in any case, and off for every other text.</summary>
    /// <param name="text">What the switch holds.</param>
    /// <param name="expected">Whether the sandbox is chosen.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("false", false)]
    [InlineData("1", false)]
    [InlineData("", false)]
    public void ToConnection_SwitchText_IsReadByTheWordTrueOnly(string text, bool expected)
    {
        var connection = DynadotSettings.ToConnection(
            Reader(new Dictionary<string, string> { [DynadotSettings.TestModeKey] = text }));

        Assert.Equal(expected, connection.TestMode);
    }

    /// <summary>The three keys are the ones the manifest declares, so the host and the plugin agree.</summary>
    [Fact]
    public void Keys_AreTheSettingKeysOfTheManifest()
    {
        using var manifest = RepositoryFiles.ReadManifest();
        var keys = manifest.RootElement.GetProperty("settings")
            .EnumerateArray()
            .Select(setting => setting.GetProperty("key").GetString())
            .ToList();

        Assert.Equal(
            new string?[]
            {
                DynadotSettings.ApiKeyKey,
                DynadotSettings.ApiSecretKey,
                DynadotSettings.TestModeKey,
            },
            keys);
    }
}
