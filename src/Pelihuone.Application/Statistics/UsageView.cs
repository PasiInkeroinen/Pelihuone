using Pelihuone.Domain.Bookings;

namespace Pelihuone.Application.Statistics;

/// <summary>
/// Käyttöaste jaksolle (sääntö 29). Ei nimiä eikä käyttäjiä (kielto 8).
/// </summary>
/// <param name="From">Ensimmäinen päivä.</param>
/// <param name="To">Viimeinen päivä.</param>
/// <param name="Stations">Pisteittäin.</param>
/// <param name="Days">Päivittäin.</param>
/// <param name="Bookings">Voimassa olevien varausten määrä.</param>
/// <param name="Cancelled">Perutut varaukset syittäin.</param>
/// <param name="RoomEvents">Tapahtumien aika aukioloajan sisällä.</param>
public sealed record UsageView(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<StationUsage> Stations,
    IReadOnlyList<DayUsage> Days,
    int Bookings,
    IReadOnlyDictionary<CancellationReason, int> Cancelled,
    TimeSpan RoomEvents);
