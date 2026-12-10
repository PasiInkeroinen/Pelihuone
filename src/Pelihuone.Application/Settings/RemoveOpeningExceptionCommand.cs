namespace Pelihuone.Application.Settings;

/// <summary>
/// Pyyntö poistaa poikkeuspäivä.
/// </summary>
/// <param name="Day">Päivä.</param>
public sealed record RemoveOpeningExceptionCommand(DateOnly Day);
