namespace Pelihuone.Application.Notifications;

/// <summary>
/// Pyyntö lähettää jonossa odottavat ilmoitukset.
/// </summary>
/// <param name="IncludeFailed">Lähetetäänkö myös epäonnistuneet. Vain admin (sääntö 20); pyynnön lopun lähetys ei ota niitä.</param>
public sealed record SendPendingNotificationsCommand(bool IncludeFailed);
