namespace Pelihuone.Application.Availability;

/// <summary>
/// Pyyntö lukea oma käytetty aika päivältä.
/// </summary>
/// <param name="Day">Pelihuoneen paikallinen päivä.</param>
public sealed record GetUsedTimeQuery(DateOnly Day);
