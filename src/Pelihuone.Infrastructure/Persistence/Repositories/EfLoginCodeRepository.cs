using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Kirjautumiskoodien tallennus SQLiteen. Vain tiiviste (kielto 8).
/// </summary>
public sealed class EfLoginCodeRepository : ILoginCodeRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfLoginCodeRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LoginCode>> FindUsableForEmailAsync(Email email, DateTimeOffset now, CancellationToken cancellationToken) =>
        await _db.LoginCodes
            .Where(c => c.Email == email && c.UsedAt == null && c.InvalidatedAt == null && c.ExpiresAt > now)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<LoginCode>> FindCreatedSinceAsync(Email email, DateTimeOffset since, CancellationToken cancellationToken) =>
        await _db.LoginCodes.Where(c => c.Email == email && c.CreatedAt > since).OrderBy(c => c.CreatedAt).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(LoginCode loginCode) => _db.LoginCodes.Add(loginCode);
}
