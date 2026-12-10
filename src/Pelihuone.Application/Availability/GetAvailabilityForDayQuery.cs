namespace Pelihuone.Application.Availability;

/// <summary>
/// Pyyntö lukea päivän varatut ja vapaat ajat.
/// </summary>
/// <param name="Day">Pelihuoneen paikallinen päivä.</param>
public sealed record GetAvailabilityForDayQuery(DateOnly Day);
