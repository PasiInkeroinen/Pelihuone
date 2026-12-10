namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö kirjautua koodilla.
/// </summary>
/// <param name="Email">Sähköpostiosoite.</param>
/// <param name="Code">Sähköpostiin lähetetty koodi.</param>
public sealed record LoginWithCodeCommand(string Email, string Code);
