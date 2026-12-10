namespace Pelihuone.Application.Settings;

/// <summary>
/// Pyyntö asettaa varausasetukset.
/// </summary>
/// <param name="TimeUnit">Aikayksikkö.</param>
/// <param name="MinimumDuration">Vähimmäiskesto.</param>
/// <param name="MaximumDuration">Enimmäiskesto.</param>
/// <param name="DailyQuota">Päiväkiintiö.</param>
/// <param name="BookingHorizon">Varaushorisontti.</param>
public sealed record SetBookingPolicyCommand(TimeSpan TimeUnit, TimeSpan MinimumDuration, TimeSpan MaximumDuration, TimeSpan DailyQuota, TimeSpan BookingHorizon);
