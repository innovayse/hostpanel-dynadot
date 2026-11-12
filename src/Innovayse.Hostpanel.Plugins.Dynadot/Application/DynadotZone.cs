using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Application;

/// <summary>
/// The result of reading a domain for a change of its zone: the domain whose zone Dynadot hosts, or the outcome that
/// ends the operation because the domain is missing or its zone is elsewhere.
/// </summary>
internal sealed class DynadotZone
{
    /// <summary>The domain as it was read, or null when the operation ended.</summary>
    private readonly DynadotLoaded<DynadotDomainInfo>? _loaded;

    /// <summary>Initializes a new instance of the <see cref="DynadotZone"/> class.</summary>
    /// <param name="loaded">The domain, or null.</param>
    /// <param name="refusal">The outcome that ends the operation, or null.</param>
    private DynadotZone(DynadotLoaded<DynadotDomainInfo>? loaded, OperationResult<RegistrarRefusalReason>? refusal)
    {
        _loaded = loaded;
        Refusal = refusal;
    }

    /// <summary>Gets the outcome that ends the operation, or null when the zone can be changed.</summary>
    public OperationResult<RegistrarRefusalReason>? Refusal { get; }

    /// <summary>Gets the domain as it was read. Ask only after <see cref="Refusal"/> turned out to be null.</summary>
    /// <exception cref="InvalidOperationException">The operation ended, so no domain is loaded.</exception>
    public DynadotLoaded<DynadotDomainInfo> Loaded =>
        _loaded ?? throw new InvalidOperationException("The operation ended, so no zone is loaded.");

    /// <summary>Builds the result of a domain whose zone can be changed.</summary>
    /// <param name="loaded">The domain.</param>
    /// <returns>The result.</returns>
    public static DynadotZone Open(DynadotLoaded<DynadotDomainInfo> loaded)
    {
        return new DynadotZone(loaded, null);
    }

    /// <summary>Builds the result of an operation that ends here.</summary>
    /// <param name="refusal">The outcome.</param>
    /// <returns>The result.</returns>
    public static DynadotZone Ended(OperationResult<RegistrarRefusalReason> refusal)
    {
        return new DynadotZone(null, refusal);
    }
}
