namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö asettaa oma näyttönimi.
/// </summary>
/// <param name="DisplayName">Näyttönimi.</param>
public sealed record SetDisplayNameCommand(string DisplayName);
