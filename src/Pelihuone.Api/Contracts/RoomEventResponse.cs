using Pelihuone.Application.Events;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Tapahtuma-vastaus (rajapinta.md, Kentät). Järjestäjän näyttönimi vain kirjautuneelle (sääntö 25).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Organizer">Järjestäjän näyttönimi.</param>
/// <param name="Actions">Toiminnot, jotka pyytäjä voi tehdä nyt: <c>peru</c> (ADR 0010).</param>
public sealed record RoomEventResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nimi")] string Name,
    [property: JsonPropertyName("kuvaus")] string Description,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("jarjestaja")] string? Organizer,
    [property: JsonPropertyName("toiminnot")] IReadOnlyList<string> Actions)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Tapahtuma.</param>
    /// <returns>Vastaus.</returns>
    public static RoomEventResponse From(RoomEventView view) =>
        new(view.Id, view.Name, view.Description, Wire.Instant(view.Start), Wire.Instant(view.End), view.OrganizerDisplayName, view.Actions.Select(Wire.Action).ToList());
}
