namespace Pelihuone.Application.Settings;

/// <summary>
/// Pyyntö asettaa viikonpäivien aukioloajat. Puuttuva päivä on suljettu.
/// </summary>
/// <param name="Days">Avoimet päivät ja niiden ajat.</param>
public sealed record SetOpeningHoursCommand(IReadOnlyDictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> Days);
