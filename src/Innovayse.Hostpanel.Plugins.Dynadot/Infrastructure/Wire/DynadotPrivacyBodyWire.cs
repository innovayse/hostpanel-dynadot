namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that changes the WHOIS privacy of a domain.</summary>
/// <param name="PrivacyLevel">The word of the level.</param>
internal sealed record DynadotPrivacyBodyWire(string PrivacyLevel);
