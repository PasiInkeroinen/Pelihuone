namespace Pelihuone.Application.Statistics;

/// <summary>
/// Päivän käyttöaste kaikkien pisteiden yli (sääntö 29).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Booked">Pisteiden varattu aika yhteensä.</param>
/// <param name="Open">Päivän aukioloaika.</param>
/// <param name="Percent">Varattu aika jaettuna aukioloajalla kertaa pisteiden määrä, tai <c>null</c> suljettuna päivänä.</param>
public sealed record DayUsage(DateOnly Day, TimeSpan Booked, TimeSpan Open, decimal? Percent);
