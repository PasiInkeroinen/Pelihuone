using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö lisätä peli.
/// </summary>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus tai <c>null</c>.</param>
/// <param name="Installations">Asennukset: alusta, palvelu ja pelataanko omalla tilillä.</param>
public sealed record AddGameCommand(string Name, string? Description, IReadOnlyList<(Platform Platform, string Service, bool OwnAccount)> Installations);
