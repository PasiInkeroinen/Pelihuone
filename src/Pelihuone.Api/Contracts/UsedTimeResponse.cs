using Pelihuone.Application.Availability;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Käytetty aika minuutteina (rajapinta.md, Käytetty aika).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Used">Käytetty aika.</param>
/// <param name="Quota">Päiväkiintiö.</param>
/// <param name="Remaining">Jäljellä.</param>
public sealed record UsedTimeResponse(
    [property: JsonPropertyName("paiva")] string Day,
    [property: JsonPropertyName("kaytetty")] int Used,
    [property: JsonPropertyName("kiintio")] int Quota,
    [property: JsonPropertyName("jaljella")] int Remaining)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Käytetty aika.</param>
    /// <returns>Vastaus.</returns>
    public static UsedTimeResponse From(UsedTimeView view) =>
        new(Wire.Day(view.Day), (int)view.Used.TotalMinutes, (int)view.Quota.TotalMinutes, (int)view.Remaining.TotalMinutes);
}
