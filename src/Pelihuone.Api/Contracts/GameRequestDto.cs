using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelitoive (pyynnössä vain peli ja perustelu). Toivoja näkyy vain näyttönimenä.
/// </summary>
/// <param name="Id">Tunniste; ei pyynnössä.</param>
/// <param name="Title">Toivottu peli.</param>
/// <param name="Reason">Perustelu.</param>
/// <param name="Requester">Toivojan näyttönimi; ei pyynnössä.</param>
/// <param name="CreatedAt">Luontihetki; ei pyynnössä.</param>
public sealed record GameRequestDto(
    [property: JsonPropertyName("id")] Guid? Id,
    [property: JsonPropertyName("peli")] string? Title,
    [property: JsonPropertyName("perustelu")] string? Reason,
    [property: JsonPropertyName("toivoja")] string? Requester,
    [property: JsonPropertyName("luotu")] string? CreatedAt)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Toive.</param>
    /// <returns>Vastaus.</returns>
    public static GameRequestDto From(GameRequestView view) =>
        new(view.Id, view.Title, view.Reason, view.RequesterDisplayName, Wire.Instant(view.CreatedAt));
}
