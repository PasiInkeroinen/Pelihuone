using Pelihuone.Application.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Pyynnön tekijä testissä; API:ssa sen täyttää istunto.
/// </summary>
internal sealed class FakeCurrentUser : ICurrentUser
{
    /// <summary>
    /// Luo tekijän.
    /// </summary>
    /// <param name="userId">Käyttäjän tunniste tai <c>null</c> vierailijalle.</param>
    /// <param name="role">Rooli.</param>
    internal FakeCurrentUser(Guid? userId, Role role)
    {
        UserId = userId;
        Role = role;
    }

    /// <inheritdoc />
    public Guid? UserId { get; }

    /// <inheritdoc />
    public Role Role { get; }
}
