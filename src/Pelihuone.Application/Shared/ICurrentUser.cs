using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Shared;

/// <summary>
/// Pyynnön tekijä. API täyttää sen istunnosta (<c>SessionAuthenticationHandler</c>); vierailijalla ei ole tunnistetta.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Käyttäjän tunniste tai <c>null</c>, jos pyyntö on vierailijan.</summary>
    Guid? UserId { get; }

    /// <summary>Rooli; vierailijalla <see cref="Role.Visitor"/>.</summary>
    Role Role { get; }
}
