namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that changes the registrar lock of a domain.</summary>
/// <param name="Lock">True to lock the domain, false to unlock it.</param>
internal sealed record DynadotLockBodyWire(bool Lock);
