using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Vikailmoitus (pyynnössä vain piste ja kuvaus). Ilmoittaja näkyy vain näyttönimenä.
/// </summary>
/// <param name="Id">Tunniste; ei pyynnössä.</param>
/// <param name="StationCode">Pelipiste.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Reporter">Ilmoittajan näyttönimi; ei pyynnössä.</param>
/// <param name="CreatedAt">Luontihetki; ei pyynnössä.</param>
public sealed record FaultReportDto(
    [property: JsonPropertyName("id")] Guid? Id,
    [property: JsonPropertyName("pelipiste")] string? StationCode,
    [property: JsonPropertyName("kuvaus")] string? Description,
    [property: JsonPropertyName("ilmoittaja")] string? Reporter,
    [property: JsonPropertyName("luotu")] string? CreatedAt)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Ilmoitus.</param>
    /// <returns>Vastaus.</returns>
    public static FaultReportDto From(FaultReportView view) =>
        new(view.Id, view.StationCode, view.Description, view.ReporterDisplayName, Wire.Instant(view.CreatedAt));
}
