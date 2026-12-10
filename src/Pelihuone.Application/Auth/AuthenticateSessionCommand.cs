namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö tunnistaa laiteistunto pyynnön istuntotunnisteesta.
/// </summary>
/// <param name="Token">Istuntotunniste otsakkeesta <c>Authorization: Bearer</c>.</param>
public sealed record AuthenticateSessionCommand(string Token);
