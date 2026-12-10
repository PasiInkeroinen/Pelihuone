using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Estojen tallennus SQLiteen.
/// </summary>
public sealed class EfSuspensionRepository : ISuspensionRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfSuspensionRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<Suspension?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Suspensions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Suspension>> FindCurrentForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await _db.Suspensions.Where(s => s.UserId == userId && s.LiftedAt == null && s.End > now).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Suspension>> FindCurrentAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        await _db.Suspensions.Where(s => s.LiftedAt == null && s.End > now).OrderBy(s => s.Start).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(Suspension suspension) => _db.Suspensions.Add(suspension);
}
