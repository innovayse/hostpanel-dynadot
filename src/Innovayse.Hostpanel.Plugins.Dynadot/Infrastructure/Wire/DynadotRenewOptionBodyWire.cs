namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that changes the renewal setting of a domain.</summary>
/// <param name="RenewOption">The word of the setting.</param>
internal sealed record DynadotRenewOptionBodyWire(string RenewOption);
