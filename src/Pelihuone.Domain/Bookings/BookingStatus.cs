namespace Pelihuone.Domain.Bookings;

/// <summary>
/// Varauksen tallennettu tila. Päättynyt lasketaan, eikä sitä tallenneta (kielto 6, <see cref="BookingState"/>).
/// </summary>
public enum BookingStatus
{
    /// <summary>Voimassa, myös etuajassa lopetettu (sääntö 11).</summary>
    Active = 0,

    // Arvo 1 oli check-in (sääntö 10, poistettu). Peruttu pitää arvonsa, koska tietokannan uniikki-indeksi
    // ja vanhat rivit käyttävät lukua 2 (ADR 0002).

    /// <summary>Peruttu (sääntö 9).</summary>
    Cancelled = 2,
}
