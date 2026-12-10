using Pelihuone.Application.Statistics;
using Pelihuone.Domain.Bookings;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Käyttöaste jaksolle (spec 012). Ajat minuutteina, käyttöaste prosentteina; suljetulta päivältä käyttöaste puuttuu.
/// </summary>
/// <param name="FirstDay">Ensimmäinen päivä.</param>
/// <param name="LastDay">Viimeinen päivä.</param>
/// <param name="Stations">Pisteittäin.</param>
/// <param name="Days">Päivittäin.</param>
/// <param name="Bookings">Voimassa olevien varausten määrä.</param>
/// <param name="Cancelled">Perutut syittäin: <c>varaaja</c>, <c>admin</c>, <c>tapahtuma</c>, <c>esto</c>.</param>
/// <param name="RoomEvents">Tapahtumien minuutit.</param>
public sealed record UsageResponse(
    [property: JsonPropertyName("alku")] string FirstDay,
    [property: JsonPropertyName("loppu")] string LastDay,
    [property: JsonPropertyName("pisteet")] IReadOnlyList<StationUsageResponse> Stations,
    [property: JsonPropertyName("paivat")] IReadOnlyList<DayUsageResponse> Days,
    [property: JsonPropertyName("varauksia")] int Bookings,
    [property: JsonPropertyName("perutut")] IReadOnlyDictionary<string, int> Cancelled,
    [property: JsonPropertyName("tapahtumat")] int RoomEvents)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Käyttöaste.</param>
    /// <returns>Vastaus.</returns>
    public static UsageResponse From(UsageView view) => new(
        Wire.Day(view.From),
        Wire.Day(view.To),
        view.Stations.Select(s => new StationUsageResponse(s.StationCode, Wire.Minutes(s.Booked), Wire.Minutes(s.Open), s.Percent)).ToList(),
        view.Days.Select(d => new DayUsageResponse(Wire.Day(d.Day), Wire.Minutes(d.Booked), Wire.Minutes(d.Open), d.Percent)).ToList(),
        view.Bookings,
        view.Cancelled.ToDictionary(c => Wire.Reason((CancellationReason?)c.Key)!, c => c.Value),
        Wire.Minutes(view.RoomEvents));
}
