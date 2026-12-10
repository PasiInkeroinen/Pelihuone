namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö poistaa peli.
/// </summary>
/// <param name="GameId">Pelin tunniste.</param>
public sealed record RemoveGameCommand(Guid GameId);
