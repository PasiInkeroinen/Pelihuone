using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Peli asennuksineen.
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus.</param>
/// <param name="Installations">Asennukset.</param>
public sealed record GameView(Guid Id, string Name, string Description, IReadOnlyList<Installation> Installations)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="game">Peli.</param>
    /// <returns>Näkymä.</returns>
    public static GameView From(Game game) => new(game.Id, game.Name, game.Description, game.Installations.ToList());
}
