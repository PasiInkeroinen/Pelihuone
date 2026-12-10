using Pelihuone.Application.Settings;
using Pelihuone.Domain.Rooms;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelihuoneen asetukset (spec 008 kriteeri 1).
/// </summary>
/// <param name="OpeningHours">Aukioloajat viikonpäivittäin.</param>
/// <param name="Exceptions">Poikkeuspäivät.</param>
/// <param name="Policy">Varausasetukset.</param>
public sealed record SettingsResponse(
    [property: JsonPropertyName("aukioloajat")] IReadOnlyDictionary<string, OpeningTimeDto> OpeningHours,
    [property: JsonPropertyName("poikkeuspaivat")] IReadOnlyList<OpeningExceptionResponse> Exceptions,
    [property: JsonPropertyName("varausasetukset")] BookingPolicyDto Policy)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Asetukset.</param>
    /// <returns>Vastaus.</returns>
    public static SettingsResponse From(SettingsView view)
    {
        BookingPolicy policy = view.Policy;
        return new SettingsResponse(
            view.OpeningHours.Days.OrderBy(d => ((int)d.Key + 6) % 7).ToDictionary(
                d => Wire.Weekday(d.Key),
                d => new OpeningTimeDto(Wire.Time(d.Value.Opens), Wire.Time(d.Value.Closes))),
            view.Exceptions.Select(e => new OpeningExceptionResponse(
                Wire.Day(e.Day),
                e.Opens is null ? null : Wire.Time(e.Opens.Value),
                e.Closes is null ? null : Wire.Time(e.Closes.Value))).ToList(),
            new BookingPolicyDto(
                (int)policy.TimeUnit.TotalMinutes,
                (int)policy.MinimumDuration.TotalMinutes,
                (int)policy.MaximumDuration.TotalMinutes,
                (int)policy.DailyQuota.TotalMinutes,
                (int)policy.BookingHorizon.TotalDays));
    }
}
