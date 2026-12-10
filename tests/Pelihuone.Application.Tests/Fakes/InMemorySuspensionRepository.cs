using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Estot listassa.
/// </summary>
internal sealed class InMemorySuspensionRepository : ISuspensionRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemorySuspensionRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Suspension?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Suspensions.FirstOrDefault(s => s.Id == id);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Suspension>> FindCurrentForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Suspensions.Where(s => s.UserId == userId && s.LiftedAt is null && s.End > now).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Suspension>> FindCurrentAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Suspensions.Where(s => s.LiftedAt is null && s.End > now).OrderBy(s => s.Start).ToList();
    }

    /// <inheritdoc />
    public void Add(Suspension suspension) => _unitOfWork.Stage(() => _database.Suspensions.Add(suspension));
}
