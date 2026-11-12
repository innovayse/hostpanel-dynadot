namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>
/// The Dynadot environment a connection talks to. The two never mix: a key of one environment is refused by the other,
/// and a request meant for one must never reach the other.
/// </summary>
internal enum DynadotEnvironment
{
    /// <summary>The live API, where a registration spends real money.</summary>
    Live = 1,

    /// <summary>The sandbox API, where nothing is registered for real.</summary>
    Sandbox = 2,
}
