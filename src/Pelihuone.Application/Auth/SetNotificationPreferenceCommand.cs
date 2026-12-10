namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö kytkeä tapahtumailmoitukset päälle tai pois.
/// </summary>
/// <param name="EventNotifications">Halutaanko ilmoitukset tapahtumista.</param>
public sealed record SetNotificationPreferenceCommand(bool EventNotifications);
