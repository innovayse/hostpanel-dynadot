using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// The settings the administrator saves for the plugin, named as <c>plugin.json</c> names them. The host turns them
/// into a <see cref="RegistrarConnection"/> for every registrar call; the one call that carries no connection, the
/// status of the plugin, builds it here the same way.
/// </summary>
internal static class DynadotSettings
{
    /// <summary>The key of the API key, which the host hands over as the account name.</summary>
    public const string ApiKeyKey = "api_username";

    /// <summary>The key of the API secret, which the host hands over as the API key.</summary>
    public const string ApiSecretKey = "api_key";

    /// <summary>The key of the switch that selects the sandbox.</summary>
    public const string TestModeKey = "test_mode";

    /// <summary>The text a boolean setting holds when it is on.</summary>
    public const string TrueText = "true";

    /// <summary>Builds the connection from the saved settings.</summary>
    /// <param name="read">Reads a saved setting by its key; null when the setting is not saved.</param>
    /// <returns>
    /// The connection, with no address and no client address, and the sandbox only when the switch is on.
    /// </returns>
    public static RegistrarConnection ToConnection(Func<string, string?> read)
    {
        return new RegistrarConnection(
            read(ApiKeyKey),
            read(ApiSecretKey),
            null,
            null,
            string.Equals(read(TestModeKey), TrueText, StringComparison.OrdinalIgnoreCase));
    }
}
