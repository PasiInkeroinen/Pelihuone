namespace Pelihuone.Domain.Notifications;

/// <summary>
/// Ilmoituksen tila jonossa (sääntö 28).
/// </summary>
public enum NotificationStatus
{
    /// <summary>Odottaa lähetystä tai uutta yritystä.</summary>
    Pending,

    /// <summary>Lähetetty.</summary>
    Sent,

    /// <summary>Yritysraja täyttyi; vain admin lähettää uudelleen.</summary>
    Failed,
}
