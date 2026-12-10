namespace Pelihuone.Domain.Bookings;

/// <summary>
/// Varauksen tila hetkellä nyt. Lasketaan metodilla <see cref="Booking.StatusAt(DateTimeOffset)"/>, ei tallenneta.
/// </summary>
public enum BookingState
{
    /// <summary>Voimassa: tuleva tai käynnissä.</summary>
    Active,

    /// <summary>Peruttu.</summary>
    Cancelled,

    /// <summary>Päättynyt: loppuhetki on ohi, myös etuajassa lopetettu (sääntö 11).</summary>
    Ended,
}
