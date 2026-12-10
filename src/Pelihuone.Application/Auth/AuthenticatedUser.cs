using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Auth;

/// <summary>
/// Tunnistettu pyynnön tekijä. Ei sisällä sähköpostia (kielto 8).
/// </summary>
/// <param name="UserId">Käyttäjän tunniste.</param>
/// <param name="Role">Rooli.</param>
public sealed record AuthenticatedUser(Guid UserId, Role Role);
