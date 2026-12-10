namespace Pelihuone.Application.Rooms;

/// <summary>
/// Pyyntö siirtää pelipiste huoneessa.
/// </summary>
/// <param name="Code">Tunnus.</param>
/// <param name="X">Sarake.</param>
/// <param name="Y">Rivi.</param>
public sealed record MoveStationCommand(string Code, int X, int Y);
