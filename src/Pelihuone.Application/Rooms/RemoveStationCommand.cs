namespace Pelihuone.Application.Rooms;

/// <summary>
/// Pyyntö poistaa pelipiste pysyvästi.
/// </summary>
/// <param name="Code">Tunnus.</param>
public sealed record RemoveStationCommand(string Code);
