namespace Pelihuone.Domain.Shared;

/// <summary>
/// Kello. Domain ja Application saavat nyt-hetken vain tämän kautta (arkkitehtuuri.md, kielto 5).
/// Toteutus on Infrastructuressa; testissä kello on kiinteä ja siirrettävä.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Palauttaa nyt-hetken UTC:nä.
    /// </summary>
    /// <returns>Nyt-hetki.</returns>
    DateTimeOffset Now();
}
