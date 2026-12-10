using Pelihuone.Application.Shared;
using Pelihuone.Domain.Users;
using System.Security.Claims;

namespace Pelihuone.Api.Auth;

/// <summary>
/// Pyynnön tekijä istunnosta, jonka <see cref="SessionAuthenticationHandler"/> tunnisti. Ilman istuntoa vierailija.
/// </summary>
internal sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Luo tekijän.
    /// </summary>
    /// <param name="httpContextAccessor">Pyyntö.</param>
    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out Guid id) ? id : null;

    /// <inheritdoc />
    public Role Role =>
        UserId is not null && Enum.TryParse(Principal?.FindFirstValue(ClaimTypes.Role), out Role role) ? role : Role.Visitor;

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;
}
