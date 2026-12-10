using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Laiteistuntojen tallennus SQLiteen. Tallennetaan vain istuntotunnisteen tiiviste (kielto 8).
/// </summary>
public sealed class EfSessionRepository : ISessionRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfSessionRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<DeviceSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        _db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash, cancellationToken);

    /// <inheritdoc />
    public void Add(DeviceSession session) => _db.Sessions.Add(session);
}
