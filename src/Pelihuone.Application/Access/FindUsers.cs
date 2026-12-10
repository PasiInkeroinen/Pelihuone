using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Hae käyttäjiä (spec 014 kriteerit 1–3). Toteuttaa säännöt 20 (vain admin) ja 25 (osoitteella haettaessa osoite ei palaa vastauksessa).
/// </summary>
public sealed class FindUsers
{
    private readonly IUserRepository _users;
    private readonly ISuspensionRepository _suspensions;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="users">Käyttäjät.</param>
    /// <param name="suspensions">Estot.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public FindUsers(IUserRepository users, ISuspensionRepository suspensions, IClock clock, ICurrentUser currentUser)
    {
        _users = users;
        _suspensions = suspensions;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Hakee käyttäjät näyttönimen osalla tai osoitteella.
    /// </summary>
    /// <param name="query">Hakuehto ja sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu käyttäjiä tai sääntövirhe.</returns>
    public async Task<Result<Page<UserSummaryView>>> Execute(FindUsersQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Result<Page<UserSummaryView>>.Fail(adminId.Violation);
        }

        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<UserSummaryView>>.Fail(paging.Violation);
        }

        (IReadOnlyList<User> items, int total) = await SearchAsync(query, cancellationToken);
        DateTimeOffset now = _clock.Now();
        Dictionary<Guid, DateTimeOffset> suspendedUntil = (await _suspensions.FindCurrentAsync(now, cancellationToken))
            .Where(s => s.IsActiveAt(now))
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.Max(s => s.End));

        List<UserSummaryView> views = items
            .Select(u => new UserSummaryView(u.Id, u.DisplayName, u.Role, suspendedUntil.TryGetValue(u.Id, out DateTimeOffset until) ? until : null))
            .ToList();
        return Result<Page<UserSummaryView>>.Ok(new Page<UserSummaryView>(views, query.PageNumber, query.PageSize, total));
    }

    private async Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(FindUsersQuery query, CancellationToken cancellationToken)
    {
        if (query.Email is not null)
        {
            // Rikkinäinen osoite on vain osoite, jota ei löydy; vastaus ei kerro, miksi.
            Result<Email> email = Email.Create(query.Email);
            User? user = email.IsSuccess ? await _users.FindByEmailAsync(email.Value, cancellationToken) : null;
            if (user is null)
            {
                return (Array.Empty<User>(), 0);
            }

            return (query.PageNumber == 1 ? [user] : Array.Empty<User>(), 1);
        }

        return await _users.SearchByDisplayNameAsync(query.Text?.Trim() ?? string.Empty, (query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);
    }
}
