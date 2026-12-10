using Pelihuone.Application.Events;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Järjestetty tapahtuma ja sen perumat varaukset (spec 002 kriteerit 1 ja 2).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="Organizer">Järjestäjän näyttönimi.</param>
/// <param name="Actions">Toiminnot, jotka pyytäjä voi tehdä nyt: <c>peru</c> (ADR 0010).</param>
/// <param name="CancelledBookings">Perutut varaukset: kenelle pitäisi ilmoittaa.</param>
public sealed record OrganizeRoomEventResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("nimi")] string Name,
    [property: JsonPropertyName("kuvaus")] string Description,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("jarjestaja")] string? Organizer,
    [property: JsonPropertyName("toiminnot")] IReadOnlyList<string> Actions,
    [property: JsonPropertyName("perututVaraukset")] IReadOnlyList<CancelledBookingResponse> CancelledBookings)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="organized">Tapahtuma ja perutut varaukset.</param>
    /// <returns>Vastaus.</returns>
    public static OrganizeRoomEventResponse From(OrganizedRoomEvent organized)
    {
        RoomEventView view = organized.RoomEvent;
        return new OrganizeRoomEventResponse(
            view.Id,
            view.Name,
            view.Description,
            Wire.Instant(view.Start),
            Wire.Instant(view.End),
            view.OrganizerDisplayName,
            view.Actions.Select(Wire.Action).ToList(),
            organized.CancelledBookings.Select(CancelledBookingResponse.From).ToList());
    }
}
