namespace Pelihuone.Application.Auth;

/// <summary>
/// Pyyntö päättää laiteistunto.
/// </summary>
/// <param name="Token">Päätettävän istunnon tunniste (pyynnön oma istunto).</param>
public sealed record LogoutCommand(string Token);
