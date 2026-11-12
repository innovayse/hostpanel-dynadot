namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>
/// The members every answer of the API has: the status code, a message and, for a refusal, the error. A call that
/// changes something and answers nothing else is confirmed by this shape alone.
/// </summary>
/// <param name="Code">The code the answer repeats from its HTTP status.</param>
/// <param name="Message">The short phrase of the status. Never read for a decision.</param>
/// <param name="Error">The error of a refusal, or null.</param>
internal sealed record DynadotStatusWire(int? Code, string? Message, DynadotErrorWire? Error);
