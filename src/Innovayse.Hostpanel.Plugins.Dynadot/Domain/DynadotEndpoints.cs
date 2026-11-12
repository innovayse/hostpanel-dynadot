using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>The only two hosts the plugin talks to, one for each environment, both on the https port.</summary>
internal static class DynadotEndpoints
{
    /// <summary>The host of the live API.</summary>
    public const string LiveHost = "api.dynadot.com";

    /// <summary>The host of the sandbox API.</summary>
    public const string SandboxHost = "api-sandbox.dynadot.com";

    /// <summary>Gets the host an environment talks to.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The host name, without a scheme.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="environment"/> is not a defined value.</exception>
    public static string HostOf(DynadotEnvironment environment)
    {
        return environment switch
        {
            DynadotEnvironment.Live => LiveHost,
            DynadotEnvironment.Sandbox => SandboxHost,
            _ => throw new ArgumentOutOfRangeException(nameof(environment), environment, "Not a Dynadot environment."),
        };
    }
}
