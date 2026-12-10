using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Rooms;

/// <summary>
/// Pyyntö lisätä pelipiste.
/// </summary>
/// <param name="Code">Tunnus, esim. <c>PC-7</c>.</param>
/// <param name="Platform">Alusta.</param>
public sealed record AddStationCommand(string Code, Platform Platform);
