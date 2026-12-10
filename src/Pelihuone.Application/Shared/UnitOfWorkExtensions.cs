using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Shared;

/// <summary>
/// Ajaa use casen kirjoittavan osan yhdessä yksikössä (ADR 0002).
/// </summary>
internal static class UnitOfWorkExtensions
{
    /// <summary>
    /// Aloittaa yksikön, ajaa tarkistukset ja muutokset, tallentaa tuloksen kerran ja päättää yksikön aina.
    /// </summary>
    /// <typeparam name="T">Tuloksen arvon tyyppi.</typeparam>
    /// <param name="unitOfWork">Yksikkö.</param>
    /// <param name="work">Tarkistukset ja muutokset.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <param name="commitOnFailure">
    /// Tallennetaanko muutokset myös, kun sääntö hylkää. Tarvitaan, kun hylkäys itse muuttaa tilaa
    /// (väärä kirjautumisyritys lasketaan, sääntö 22).
    /// </param>
    /// <returns>Työn tulos.</returns>
    internal static async Task<Result<T>> RunAsync<T>(this IUnitOfWork unitOfWork, Func<Task<Result<T>>> work, CancellationToken cancellationToken, bool commitOnFailure = false)
    {
        await unitOfWork.BeginAsync(cancellationToken);
        try
        {
            Result<T> result = await work();
            if (result.IsSuccess || commitOnFailure)
            {
                await unitOfWork.CommitAsync(cancellationToken);
            }

            return result;
        }
        finally
        {
            // Ei peruutusta: yksikkö päätetään aina, myös kun pyyntö peruttiin.
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
    }
}
