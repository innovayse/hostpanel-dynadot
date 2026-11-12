namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>The expiry Dynadot confirms for a domain after a registration or a renewal it carried out.</summary>
/// <param name="ExpiresAt">When the registration now ends.</param>
internal sealed record DynadotExpiry(DateTimeOffset ExpiresAt);
