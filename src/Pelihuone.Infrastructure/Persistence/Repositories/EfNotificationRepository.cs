using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Ilmoitusjonon tallennus SQLiteen (ADR 0007).
/// </summary>
public sealed class EfNotificationRepository : INotificationRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfNotificationRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public void Add(Notification notification) => _db.Notifications.Add(notification);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Notification>> FindSendableAsync(bool includeFailed, int take, CancellationToken cancellationToken) =>
        await _db.Notifications
            .Where(n => n.Status == NotificationStatus.Pending || (includeFailed && n.Status == NotificationStatus.Failed))
            .OrderBy(n => n.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(NotificationStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        IQueryable<Notification> query = _db.Notifications.Where(n => status == null || n.Status == status).OrderByDescending(n => n.CreatedAt);
        int total = await query.CountAsync(cancellationToken);
        List<Notification> items = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }
}
