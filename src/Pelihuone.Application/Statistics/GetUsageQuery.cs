namespace Pelihuone.Application.Statistics;

/// <summary>
/// Pyyntö laskea käyttöaste jaksolle. Molemmat päivät kuuluvat jaksoon.
/// </summary>
/// <param name="From">Ensimmäinen päivä.</param>
/// <param name="To">Viimeinen päivä.</param>
public sealed record GetUsageQuery(DateOnly From, DateOnly To);
