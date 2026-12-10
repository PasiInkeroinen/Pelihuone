namespace Pelihuone.Domain.Notifications;

/// <summary>
/// Mistä ilmoitus kertoo (sääntö 27).
/// </summary>
public enum NotificationKind
{
    /// <summary>Uusi tapahtuma huoneessa.</summary>
    RoomEventOrganized,

    /// <summary>Tapahtuma peruttiin.</summary>
    RoomEventCancelled,

    /// <summary>Varaus peruttiin tapahtuman vuoksi.</summary>
    BookingCancelledByRoomEvent,

    /// <summary>Admin perui varauksen.</summary>
    BookingCancelledByAdmin,

    /// <summary>Käyttäjä estettiin.</summary>
    Suspended,

    /// <summary>Pelipisteestä tehtiin vikailmoitus.</summary>
    FaultReported,
}
