namespace Pelihuone.Application.Events;

/// <summary>
/// Pyyntö perua tapahtuma.
/// </summary>
/// <param name="RoomEventId">Tapahtuman tunniste.</param>
public sealed record CancelRoomEventCommand(Guid RoomEventId);
