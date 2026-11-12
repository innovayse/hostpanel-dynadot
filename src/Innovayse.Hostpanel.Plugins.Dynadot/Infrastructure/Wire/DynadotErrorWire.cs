namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The error member of an answer that refuses a call, as the documentation shows it.</summary>
/// <param name="Description">
/// The sentence Dynadot gives. It can name a domain, so it is only compared with the sentences of the documentation and
/// is never logged, returned or put in a message.
/// </param>
internal sealed record DynadotErrorWire(string? Description);
