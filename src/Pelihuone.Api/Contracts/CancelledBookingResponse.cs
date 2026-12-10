using Pelihuone.Application.Events;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Tapahtuman peruma varaus. Varaaja vain tunnisteena (spec 002 kriteeri 27).
/// </summary>
/// <param name="Id">Varauksen tunniste.</param>
/// <param name="StationCode">Pelipisteen tunnus.</param>
/// <param name="Start">Alku UTC:nä.</param>
/// <param name="End">Loppu UTC:nä.</param>
/// <param name="BookerId">Varaajan tunniste.</param>
public sealed record CancelledBookingResponse(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("pelipiste")] string StationCode,
    [property: JsonPropertyName("alku")] string Start,
    [property: JsonPropertyName("loppu")] string End,
    [property: JsonPropertyName("varaaja")] Guid BookerId)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="booking">Peruttu varaus.</param>
    /// <returns>Vastaus.</returns>
    public static CancelledBookingResponse From(CancelledBooking booking) =>
        new(booking.BookingId, booking.StationCode, Wire.Instant(booking.Start), Wire.Instant(booking.End), booking.UserId);
}
