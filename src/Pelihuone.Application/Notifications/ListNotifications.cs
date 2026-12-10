using Pelihuone.Application.Shared;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Notifications;

/// <summary>
/// Listaa ilmoitusjonon uusin ensin (spec 011 kriteeri 12). Toteuttaa säännön 20: vain admin.
/// </summary>
public sealed class ListNotifications
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Luo use casen.
    /// </summary>
    /// <param name="notifications">Ilmoitusjono.</param>
    /// <param name="users">Käyttäjät näyttönimiä varten.</param>
    /// <param name="currentUser">Pyynnön tekijä.</param>
    public ListNotifications(INotificationRepository notifications, IUserRepository users, ICurrentUser currentUser)
    {
        _notifications = notifications;
        _users = users;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Listaa ilmoitukset.
    /// </summary>
    /// <param name="query">Tila ja sivu.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Sivu ilmoituksia tai sääntövirhe.</returns>
    public async Task<Result<Page<NotificationView>>> Execute(ListNotificationsQuery query, CancellationToken cancellationToken)
    {
        Result<Guid> adminId = Permissions.RequireAdmin(_currentUser);
        if (adminId.IsFailure)
        {
            return Result<Page<NotificationView>>.Fail(adminId.Violation);
        }

        Result paging = Paging.Check(query.PageNumber, query.PageSize);
        if (paging.IsFailure)
        {
            return Result<Page<NotificationView>>.Fail(paging.Violation);
        }

        (IReadOnlyList<Notification> items, int total) = await _notifications.ListAsync(query.Status, (query.PageNumber - 1) * query.PageSize, query.PageSize, cancellationToken);
        IReadOnlyDictionary<Guid, string?> names = await _users.FindDisplayNamesAsync(items.Select(n => n.RecipientId).Distinct().ToArray(), cancellationToken);
        List<NotificationView> views = items
            .Select(n => new NotificationView(n.Id, n.Kind, n.Status, n.Attempts, n.CreatedAt, n.Subject, names.TryGetValue(n.RecipientId, out string? name) ? name : null))
            .ToList();
        return Result<Page<NotificationView>>.Ok(new Page<NotificationView>(views, query.PageNumber, query.PageSize, total));
    }
}
