using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Availability;

/// <summary>
/// Yhden pelipisteen varatut välit päivänä. Vapaat välit ovat varattujen välisiä aikoja aukioloajan sisällä.
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Platform">Alusta.</param>
/// <param name="Status">Pisteen tila.</param>
/// <param name="Booked">Varatut välit alkuhetken mukaan.</param>
public sealed record StationDay(string StationCode, Platform Platform, StationStatus Status, IReadOnlyList<BookedSlot> Booked);
