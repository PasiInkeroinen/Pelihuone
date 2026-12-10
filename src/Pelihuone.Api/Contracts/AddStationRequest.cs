using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelipisteen lisäys.
/// </summary>
/// <param name="Code">Tunnus.</param>
/// <param name="Platform">Alusta: <c>pc</c>, <c>ps5</c> tai <c>switch</c>.</param>
public sealed record AddStationRequest(
    [property: JsonPropertyName("tunnus")] string? Code,
    [property: JsonPropertyName("alusta")] string? Platform);
