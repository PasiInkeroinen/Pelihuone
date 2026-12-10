namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö lähettää kirjautumiskoodi.
/// </summary>
/// <param name="Email">Sähköpostiosoite.</param>
public sealed record RequestLoginCodeCommand(string Email);
