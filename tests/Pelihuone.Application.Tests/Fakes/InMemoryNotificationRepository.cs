using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Ilmoitusjono muistissa. Lisäys näkyy vasta, kun yksikkö hyväksytään.
/// </summary>
internal sealed class InMemoryNotificationRepository : INotificationRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Muistitietokanta.</param>
    /// <param name="unitOfWork">Yksikkö.</param>
    internal InMemoryNotificationRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public void Add(Notification notification) => _unitOfWork.Stage(() => _database.Notifications.Add(notification));

    /// <inheritdoc />
    public async Task<IReadOnlyList<Notification>> FindSendableAsync(bool includeFailed, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Notifications
            .Where(n => n.Status == NotificationStatus.Pending || (includeFailed && n.Status == NotificationStatus.Failed))
            .OrderBy(n => n.CreatedAt)
            .Take(take)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(NotificationStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        List<Notification> matches = _database.Notifications.Where(n => status is null || n.Status == status).OrderByDescending(n => n.CreatedAt).ToList();
        return (matches.Skip(skip).Take(take).ToList(), matches.Count);
    }
}
