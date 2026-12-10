using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Pyyntö antaa käyttäjälle rooli.
/// </summary>
/// <param name="UserId">Käyttäjä.</param>
/// <param name="Role">Opiskelija tai admin.</param>
public sealed record AssignRoleCommand(Guid UserId, Role Role);
