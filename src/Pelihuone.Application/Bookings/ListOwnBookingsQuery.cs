namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö listata omat tulevat ja käynnissä olevat varaukset.
/// </summary>
/// <param name="PageNumber">Sivu, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko, 1–100.</param>
public sealed record ListOwnBookingsQuery(int PageNumber, int PageSize);
