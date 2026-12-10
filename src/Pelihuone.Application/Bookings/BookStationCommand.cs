using Pelihuone.Domain.Rooms;

namespace Pelihuone.Application.Bookings;

/// <summary>
/// Pyyntö varata pelipiste. Varaaja on pyynnön tekijä (<see cref="Shared.ICurrentUser"/>), ei kenttä.
/// </summary>
/// <param name="StationCode">Pelipisteen tunnus, esim. <c>PC-4</c>.</param>
/// <param name="Start">Alkuhetki.</param>
/// <param name="End">Loppuhetki.</param>
/// <param name="Mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
public sealed record BookStationCommand(string StationCode, DateTimeOffset Start, DateTimeOffset End, SwitchMode? Mode);
