namespace Pelihuone.Domain.Bookings;

/// <summary>
/// Miksi varaus peruttiin (domain.md, Sanasto).
/// </summary>
public enum CancellationReason
{
    /// <summary>Varaaja perui itse.</summary>
    Booker,

    /// <summary>Admin perui (sääntö 21).</summary>
    Admin,

    /// <summary>Tapahtuma perui (sääntö 18).</summary>
    RoomEvent,

    /// <summary>Esto perui (sääntö 19).</summary>
    Suspension,
}
