namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The body of the call that renews a domain.</summary>
/// <param name="Duration">The years to add.</param>
/// <param name="Year">The year the registration now ends in, which Dynadot checks against its own record.</param>
internal sealed record DynadotRenewBodyWire(int Duration, int Year);
