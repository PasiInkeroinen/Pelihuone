using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Infrastructure.Persistence.Repositories;

/// <summary>
/// Käyttäjien tallennus SQLiteen.
/// </summary>
public sealed class EfUserRepository : IUserRepository
{
    private readonly PelihuoneDbContext _db;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfUserRepository(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<User?> FindByEmailAsync(Email email, CancellationToken cancellationToken) =>
        _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, string?>> FindDisplayNamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await _db.Users.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<User> Items, int Total)> SearchByDisplayNameAsync(string text, int skip, int take, CancellationToken cancellationToken)
    {
        // SQLiten lower() muuntaa vain ASCII-kirjaimet; ä ja ö pitää kirjoittaa samassa koossa kuin nimessä.
        string lowered = text.ToLowerInvariant();
        IQueryable<User> query = _db.Users.Where(u => u.DisplayName != null && u.DisplayName.ToLower().Contains(lowered)).OrderBy(u => u.DisplayName);
        int total = await query.CountAsync(cancellationToken);
        List<User> items = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> FindByRoleAsync(Role role, CancellationToken cancellationToken) =>
        await _db.Users.Where(u => u.Role == role).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken) =>
        await _db.Users.ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> FindByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await _db.Users.Where(u => ids.Contains(u.Id)).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(User user) => _db.Users.Add(user);
}
