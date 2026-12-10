using Pelihuone.Application.Events;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Päivän saatavuus (rajapinta.md, Saatavuus päivälle).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Opens">Avaushetki tai <c>null</c>, jos tila on suljettu.</param>
/// <param name="Closes">Sulkemishetki tai <c>null</c>, jos tila on suljettu.</param>
/// <param name="EarliestStart">Aikaisin hetki, jolloin varaus voi nyt alkaa (säännöt 1 ja 4, ADR 0010). Sama jokaiselle päivälle.</param>
/// <param name="Stations">Pelipisteet ja niiden varatut välit.</param>
/// <param name="RoomEvents">Päivän tapahtumat.</param>
public sealed record DayAvailability(
    DateOnly Day,
    DateTimeOffset? Opens,
    DateTimeOffset? Closes,
    DateTimeOffset EarliestStart,
    IReadOnlyList<StationDay> Stations,
    IReadOnlyList<RoomEventView> RoomEvents);
