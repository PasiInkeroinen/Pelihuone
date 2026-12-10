using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Listaa voimassa olevat ja tulevat estot (spec 014 kriteeri 4). Toteuttaa säännöt 19 (poistettu tai päättynyt ei näy) ja 20 (vain admin).
/// </summary>
public sealed class ListSuspensions
{
    private readonly ISuspensionRepository _suspensions;
    private readonly IUserRepository _users;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="suspensions">Estot.</param>
    /// <param name="users">Käyttäjät näyttönimiä varten.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ListSuspensions(ISuspensionRepository suspensions, IUserRepository users, IClock clock, ICurrentUser currentUser)
    {
        _suspensions = suspensions;
        _users = users;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa estot alun mukaan.
    /// </summary>
    /// <param name="query">Ei kenttiä.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Estot tai sääntövirhe.</returns>
    public async Task<Result<IReadOnlyList<ActiveSuspensionView>>> Execute(ListSuspensionsQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Result<IReadOnlyList<ActiveSuspensionView>>.Fail(adminId.Violation);
        }

        IReadOnlyList<Suspension> current = await _suspensions.FindCurrentAsync(_clock.Now(), cancellationToken);
        IReadOnlyDictionary<Guid, string?> names = await _users.FindDisplayNamesAsync(current.Select(s => s.UserId).Distinct().ToArray(), cancellationToken);
        List<ActiveSuspensionView> views = current
            .Select(s => new ActiveSuspensionView(s.Id, s.UserId, names.TryGetValue(s.UserId, out string? name) ? name : null, s.Start, s.End, s.Reason))
            .ToList();
        return Result<IReadOnlyList<ActiveSuspensionView>>.Ok(views);
    }
}
