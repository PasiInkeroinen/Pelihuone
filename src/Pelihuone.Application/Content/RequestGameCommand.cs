namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö lisätä pelitoive.
/// </summary>
/// <param name="Title">Toivottu peli.</param>
/// <param name="Reason">Perustelu tai <c>null</c>.</param>
public sealed record RequestGameCommand(string Title, string? Reason);
