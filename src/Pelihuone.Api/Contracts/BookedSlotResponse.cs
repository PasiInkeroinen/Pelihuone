using Pelihuone.Application.Availability;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varattu väli päivän saatavuudessa. Näyttönimi vain kirjautuneelle (sääntö 25).
/// </summary>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="DisplayName">Varaajan näyttönimi.</param>
/// <param name="UsesSharedTv">Varaako yhteisen TV:n.</param>
/// <param name="BookingId">Varauksen tunniste adminille ja varaajalle (spec 014).</param>
public sealed record BookedSlotResponse(
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("nayttonimi")] string? DisplayName,
    [property: JsonPropertyName("tv")] bool UsesSharedTv,
    [property: JsonPropertyName("varaus")] Guid? BookingId)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="slot">Varattu väli.</param>
    /// <returns>Vastaus.</returns>
    public static BookedSlotResponse From(BookedSlot slot) =>
        new(Wire.Instant(slot.Start), Wire.Instant(slot.End), slot.DisplayName, slot.UsesSharedTv, slot.BookingId);
}
