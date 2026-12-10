using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Kirjautumiskoodit listassa.
/// </summary>
internal sealed class InMemoryLoginCodeRepository : ILoginCodeRepository
{
    private readonly InMemoryDatabase _database;
    private readonly InMemoryUnitOfWork _unitOfWork;

    /// <summary>
    /// Luo tallennuksen.
    /// </summary>
    /// <param name="database">Tila.</param>
    /// <param name="unitOfWork">Yksikkö, johon lisäykset kerätään.</param>
    internal InMemoryLoginCodeRepository(InMemoryDatabase database, InMemoryUnitOfWork unitOfWork)
    {
        _database = database;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LoginCode>> FindUsableForEmailAsync(Email email, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.LoginCodes.Where(c => c.Email == email && c.IsUsableAt(now)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LoginCode>> FindCreatedSinceAsync(Email email, DateTimeOffset since, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return _database.LoginCodes.Where(c => c.Email == email && c.CreatedAt > since).OrderBy(c => c.CreatedAt).ToList();
    }

    /// <inheritdoc />
    public void Add(LoginCode loginCode) => _unitOfWork.Stage(() => _database.LoginCodes.Add(loginCode));
}
