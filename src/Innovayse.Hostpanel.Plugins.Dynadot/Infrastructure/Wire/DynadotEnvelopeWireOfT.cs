namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Wire;

/// <summary>The answer of a call that reads something: the status members and the data.</summary>
/// <typeparam name="T">The wire type of the data.</typeparam>
/// <param name="Code">The code the answer repeats from its HTTP status.</param>
/// <param name="Message">The short phrase of the status. Never read for a decision.</param>
/// <param name="Data">The data, or null when the answer holds none.</param>
internal sealed record DynadotEnvelopeWire<T>(int? Code, string? Message, T? Data)
    where T : class;
