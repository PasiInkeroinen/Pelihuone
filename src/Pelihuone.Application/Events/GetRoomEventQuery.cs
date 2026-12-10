namespace Pelihuone.Application.Events;

/// <summary>
/// Pyyntö lukea yksi tapahtuma.
/// </summary>
/// <param name="RoomEventId">Tapahtuman tunniste.</param>
public sealed record GetRoomEventQuery(Guid RoomEventId);
