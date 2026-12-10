using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Pelihuone.Application.Shared;
using Pelihuone.Domain.Ports;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Yksikkö SQLiten kirjoitustransaktiona (ADR 0002). <see cref="BeginAsync"/> aloittaa <c>BEGIN IMMEDIATE</c> -transaktion,
/// joten toinen samanaikainen yksikkö odottaa ja näkee ensimmäisen muutokset ennen omia tarkistuksiaan.
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    // SQLiten virhekoodi SQLITE_CONSTRAINT: uniikki-indeksi hylkäsi rivin.
    private const int SqliteConstraint = 19;

    private readonly PelihuoneDbContext _db;
    private IDbContextTransaction? _transaction;

    /// <summary>
    /// Luo yksikön.
    /// </summary>
    /// <param name="db">Pyynnön konteksti.</param>
    public EfUnitOfWork(PelihuoneDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("Yksikkö on jo aloitettu.");
        }

        // Microsoft.Data.Sqlite aloittaa oletuksena BEGIN IMMEDIATE -transaktion, joka varaa kirjoitusvuoron heti.
        _transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (_transaction is not null)
            {
                await _transaction.CommitAsync(cancellationToken);
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraint })
        {
            throw new ConflictException("Tietokannan varmistus hylkäsi päällekkäisen varauksen.", exception);
        }
    }

    /// <inheritdoc />
    public async Task RollbackAsync(CancellationToken cancellationToken)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;

        // Hylätyn yksikön muutokset eivät saa tallentua seuraavassa yksikössä.
        _db.ChangeTracker.Clear();
    }
}
