using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Eston asetus (sääntö 19).
/// </summary>
/// <param name="UserId">Estettävä käyttäjä.</param>
/// <param name="Start">Alku aikavyöhykkeen kanssa.</param>
/// <param name="End">Loppu aikavyöhykkeen kanssa.</param>
/// <param name="Reason">Syy.</param>
public sealed record SuspendRequest(
    [property: JsonPropertyName("kayttaja")] Guid? UserId,
    [property: JsonPropertyName("alku")] string? Start,
    [property: JsonPropertyName("loppu")] string? End,
    [property: JsonPropertyName("syy")] string? Reason);
