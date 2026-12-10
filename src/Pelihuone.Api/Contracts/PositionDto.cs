using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelipisteen sijainti ruudukossa.
/// </summary>
/// <param name="X">Sarake.</param>
/// <param name="Y">Rivi.</param>
public sealed record PositionDto(
    [property: JsonPropertyName("x")] int? X,
    [property: JsonPropertyName("y")] int? Y);
