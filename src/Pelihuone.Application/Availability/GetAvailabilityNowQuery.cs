namespace Pelihuone.Application.Availability;

/// <summary>
/// Pyyntö lukea, mikä on vapaana juuri nyt. Nyt-hetki tulee kellosta, ei pyynnöstä.
/// </summary>
public sealed record GetAvailabilityNowQuery;
