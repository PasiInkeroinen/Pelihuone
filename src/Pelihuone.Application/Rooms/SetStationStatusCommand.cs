using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Pyyntö asettaa pelipisteen tila: käytössä tai huollossa.
/// </summary>
/// <param name="Code">Tunnus.</param>
/// <param name="Status">Uusi tila.</param>
public sealed record SetStationStatusCommand(string Code, StationStatus Status);
