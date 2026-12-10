namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö listata sisältöä sivu kerrallaan (pelitoiveet, vikailmoitukset, tiedotteet).
/// </summary>
/// <param name="PageNumber">Sivu, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko, 1–100.</param>
public sealed record PageQuery(int PageNumber, int PageSize);
