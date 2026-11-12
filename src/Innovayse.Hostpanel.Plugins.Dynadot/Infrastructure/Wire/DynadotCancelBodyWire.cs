namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that cancels an incoming transfer order.</summary>
/// <param name="DomainName">The domain the order is for.</param>
internal sealed record DynadotCancelBodyWire(string DomainName);
