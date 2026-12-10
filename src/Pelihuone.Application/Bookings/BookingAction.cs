namespace Pelihuone.Application.Bookings;

/// <summary>
/// Toiminto, jonka pyytäjä voi tehdä varaukselle nyt (ADR 0010). Käyttöliittymä näyttää painikkeet näiden mukaan.
/// </summary>
public enum BookingAction
{
    /// <summary>Peru ennen alkua (sääntö 9).</summary>
    Cancel,

    /// <summary>Siirrä ennen alkua (sääntö 12).</summary>
    Move,

    /// <summary>Pidennä ennen alkua (sääntö 12).</summary>
    Extend,

    /// <summary>Lopeta käynnissä oleva etuajassa (sääntö 11).</summary>
    EndEarly,
}
