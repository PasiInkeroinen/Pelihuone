using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Peli asennuksineen (pyyntö ilman tunnistetta, vastaus tunnisteineen).
/// </summary>
/// <param name="Id">Tunniste; ei pyynnössä.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Installations">Asennukset.</param>
public sealed record GameDto(
    [property: JsonPropertyName("id")] Guid? Id,
    [property: JsonPropertyName("nimi")] string? Name,
    [property: JsonPropertyName("kuvaus")] string? Description,
    [property: JsonPropertyName("asennukset")] IReadOnlyList<InstallationDto>? Installations)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Peli.</param>
    /// <returns>Vastaus.</returns>
    public static GameDto From(GameView view) => new(
        view.Id,
        view.Name,
        view.Description,
        view.Installations.Select(i => new InstallationDto(Wire.Platform(i.Platform), i.Service, i.OwnAccount)).ToList());
}
