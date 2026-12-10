using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö muokata peliä. Asennukset korvataan kokonaan.
/// </summary>
/// <param name="GameId">Pelin tunniste.</param>
/// <param name="Name">Nimi.</param>
/// <param name="Description">Kuvaus tai <c>null</c>.</param>
/// <param name="Installations">Uudet asennukset.</param>
public sealed record UpdateGameCommand(Guid GameId, string Name, string? Description, IReadOnlyList<(Platform Platform, string Service, bool OwnAccount)> Installations);
