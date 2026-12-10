namespace Pelihuone.Application.Statistics;

/// <summary>
/// Pelipisteen käyttöaste jaksolla (sääntö 29).
/// </summary>
/// <param name="StationCode">Tunnus.</param>
/// <param name="Booked">Varattu aika aukioloajan sisällä.</param>
/// <param name="Open">Jakson aukioloaika.</param>
/// <param name="Percent">Käyttöaste prosentteina yhden desimaalin tarkkuudella tai <c>null</c>, kun aukioloaikaa ei ole.</param>
public sealed record StationUsage(string StationCode, TimeSpan Booked, TimeSpan Open, decimal? Percent);
