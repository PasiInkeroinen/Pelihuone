namespace Pelihuone.Application.Events;

/// <summary>
/// Pyyntö listata tulevat tapahtumat sivu kerrallaan.
/// </summary>
/// <param name="From">Päivä, josta alkaen päättymättömät tapahtumat listataan.</param>
/// <param name="PageNumber">Sivu, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko, 1–100.</param>
public sealed record ListRoomEventsQuery(DateOnly From, int PageNumber, int PageSize);
