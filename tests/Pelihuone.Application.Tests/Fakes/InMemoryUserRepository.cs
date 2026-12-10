using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Käyttäjät listassa.
/// </summary>
internal sealed class InMemoryUserRepository : IUserRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemoryUserRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.FirstOrDefault(u => u.Id == id);
    }

    /// <inheritdoc />
    public async Task<User?> FindByEmailAsync(Email email, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.FirstOrDefault(u => u.Email == email);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, string?>> FindDisplayNamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.Where(u => ids.Contains(u.Id)).ToDictionary(u => u.Id, u => u.DisplayName);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<User> Items, int Total)> SearchByDisplayNameAsync(string text, int skip, int take, CancellationToken cancellationToken)
    {
        await Task.Yield();
        List<User> matches = _database.Users
            .Where(u => u.DisplayName is not null && u.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
            .OrderBy(u => u.DisplayName, StringComparer.Ordinal)
            .ToList();
        return (matches.Skip(skip).Take(take).ToList(), matches.Count);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> FindByRoleAsync(Role role, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.Where(u => u.Role == role).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> FindByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.Users.Where(u => ids.Contains(u.Id)).ToList();
    }

    /// <inheritdoc />
    public void Add(User user) => _unitOfWork.Stage(() => _database.Users.Add(user));
}
