namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö poistaa tiedote.
/// </summary>
/// <param name="NewsId">Tiedotteen tunniste.</param>
public sealed record RemoveNewsCommand(Guid NewsId);
