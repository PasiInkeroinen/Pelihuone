using Pelihuone.Domain.Events;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Events;

/// <summary>
/// Tapahtuma vastausta varten (rajapinta.md, Tapahtuma-vastaus).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="OrganizerDisplayName">Järjestäjän näyttönimi; vain kirjautuneelle (sääntö 25).</param>
/// <param name="Actions">Toiminnot, jotka pyytäjä voi tehdä nyt (ADR 0010).</param>
public sealed record RoomEventView(
    Guid Id,
    string Name,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset End,
    string? OrganizerDisplayName,
    IReadOnlyList<RoomEventAction> Actions)
{
    /// <summary>
    /// Muodostaa näkymän tapahtumasta.
    /// </summary>
    /// <param name="roomEvent">Tapahtuma.</param>
    /// <param name="organizerDisplayName">Järjestäjän näyttönimi tai <c>null</c>.</param>
    /// <param name="requesterRole">Pyytäjän rooli: vain admin peruu tapahtuman (sääntö 20).</param>
    /// <param name="now">Nyt-hetki, josta toiminnot lasketaan.</param>
    /// <returns>Näkymä.</returns>
    public static RoomEventView From(RoomEvent roomEvent, string? organizerDisplayName, Role requesterRole, DateTimeOffset now) =>
        new(roomEvent.Id, roomEvent.Name, roomEvent.Description, roomEvent.Slot.Start, roomEvent.Slot.End, organizerDisplayName, ActionsAt(roomEvent, requesterRole, now));

    // Sama tarkistus kuin CancelRoomEvent-use casessa: rooli (sääntö 20) ja RoomEvent.CanCancel (sääntö 13) (ADR 0010).
    private static List<RoomEventAction> ActionsAt(RoomEvent roomEvent, Role requesterRole, DateTimeOffset now) =>
        requesterRole == Role.Admin && roomEvent.CanCancel(now).IsSuccess ? [RoomEventAction.Cancel] : [];
}
