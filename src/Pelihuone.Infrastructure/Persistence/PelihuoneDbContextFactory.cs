using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Luo kontekstin <c>dotnet ef migrations</c> -komennolle. Ajossa yhteys tulee konfiguraatiosta.
/// </summary>
public sealed class PelihuoneDbContextFactory : IDesignTimeDbContextFactory<PelihuoneDbContext>
{
    /// <summary>
    /// Luo kontekstin migraatioiden luontia varten.
    /// </summary>
    /// <param name="args">Komentorivin argumentit (ei käytetä).</param>
    /// <returns>Konteksti.</returns>
    public PelihuoneDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PelihuoneDbContext>().UseSqlite("Data Source=pelihuone.db").Options);
}
