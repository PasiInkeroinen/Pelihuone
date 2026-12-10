namespace Pelihuone.Application.Events;

/// <summary>
/// Pyyntö järjestää tapahtuma. Järjestäjä on pyynnön tekijä.
/// </summary>
/// <param name="Name">Nimi, esim. "Turnaus".</param>
/// <param name="Description">Kuvaus tai <c>null</c>.</param>
/// <param name="Start">Alkuhetki.</param>
/// <param name="End">Loppuhetki.</param>
public sealed record OrganizeRoomEventCommand(string Name, string? Description, DateTimeOffset Start, DateTimeOffset End);
