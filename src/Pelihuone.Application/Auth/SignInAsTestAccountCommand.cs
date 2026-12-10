namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö kirjautua testikäyttäjänä (spec 015).
/// </summary>
/// <param name="Key">Testikäyttäjän tunnus.</param>
public sealed record SignInAsTestAccountCommand(string Key);
