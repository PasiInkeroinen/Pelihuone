using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Laiteistunnot listassa.
/// </summary>
internal sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemorySessionRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<DeviceSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Sessions.FirstOrDefault(s => s.TokenHash == tokenHash);
    }

    /// <inheritdoc />
    public void Add(DeviceSession session) => _unitOfWork.Stage(() => _database.Sessions.Add(session));
}
