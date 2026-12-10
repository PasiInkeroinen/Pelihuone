using Pelihuone.Domain.Ports;

namespace Pelihuone.Application.Tests.Fakes;

/// <summary>
/// Muistissa toimiva yksikkö: varaa kirjoitusvuoron, kerää lisäykset ja tuo ne näkyviin vasta tallennuksessa.
/// <see cref="FailOnCommit"/> jäljittelee epäonnistuvaa tallennusta (spec 002 kriteeri 15).
/// </summary>
internal sealed class InMemoryUnitOfWork : IUnitOfWork
{
    private readonly InMemoryDatabase _database;
    private readonly List<Action> _pending = [];
    private bool _holdsLock;

    /// <summary>
    /// Luo yksikön.
    /// </summary>
    /// <param name="database">Tila.</param>
    internal InMemoryUnitOfWork(InMemoryDatabase database)
    {
        _database = database;
    }

    /// <summary>Kuinka monta kertaa yksikkö on tallennettu.</summary>
    internal int CommitCount { get; private set; }

    /// <summary>Kun tosi, tallennus heittää poikkeuksen eikä tuo lisäyksiä näkyviin.</summary>
    internal bool FailOnCommit { get; set; }

    /// <inheritdoc />
    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        await _database.WriteLock.WaitAsync(cancellationToken);
        _holdsLock = true;
    }

    /// <inheritdoc />
    public Task CommitAsync(CancellationToken cancellationToken)
    {
        if (FailOnCommit)
        {
            _pending.Clear();
            throw new InvalidOperationException("Tallennus epäonnistui (testi).");
        }

        foreach (Action apply in _pending)
        {
            apply();
        }

        _pending.Clear();
        CommitCount++;
        Release();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RollbackAsync(CancellationToken cancellationToken)
    {
        _pending.Clear();
        Release();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Lisää muutoksen, joka tehdään tallennuksessa.
    /// </summary>
    /// <param name="apply">Muutos.</param>
    internal void Stage(Action apply) => _pending.Add(apply);

    private void Release()
    {
        if (_holdsLock)
        {
            _holdsLock = false;
            _database.WriteLock.Release();
        }
    }
}
