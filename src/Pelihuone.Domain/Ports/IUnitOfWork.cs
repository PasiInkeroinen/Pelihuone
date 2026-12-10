namespace Pelihuone.Domain.Ports;

/// <summary>
/// Yksikkö, joka tallentaa use casen muutokset kerralla. Päällekkäisyystarkistus ja tallennus tehdään samassa yksikössä (ADR 0002):
/// use case aloittaa yksikön ennen tarkistuksia, jotta kaksi samanaikaista pyyntöä eivät molemmat onnistu.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Aloittaa yksikön ja varaa kirjoitusvuoron (SQLitessa kirjoitustransaktio). Toinen yksikkö odottaa, kunnes tämä päättyy.
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun yksikkö on alkanut.</returns>
    Task BeginAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Tallentaa kaikki yksikön muutokset yhdessä tai ei mitään, ja päättää yksikön. Use case kutsuu tätä kerran.
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun muutokset on tallennettu.</returns>
    Task CommitAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Päättää yksikön tallentamatta. Ei tee mitään, jos yksikkö on jo tallennettu tai sitä ei ole aloitettu.
    /// </summary>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun yksikkö on päättynyt.</returns>
    Task RollbackAsync(CancellationToken cancellationToken);
}
