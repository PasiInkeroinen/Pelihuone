using Pelihuone.Application.Rooms;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelipiste (spec 007).
/// </summary>
/// <param name="Code">Tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Tila.</param>
/// <param name="Position">Sijainti tai puuttuu.</param>
public sealed record StationResponse(
    [property: JsonPropertyName("tunnus")] string Code,
    [property: JsonPropertyName("alusta")] string Platform,
    [property: JsonPropertyName("tila")] string Status,
    [property: JsonPropertyName("sijainti")] PositionDto? Position)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Pelipiste.</param>
    /// <returns>Vastaus.</returns>
    public static StationResponse From(StationView view) => new(
        view.Code,
        Wire.Platform(view.Platform),
        Wire.StationStatus(view.Status),
        view.X is null ? null : new PositionDto(view.X, view.Y));
}
