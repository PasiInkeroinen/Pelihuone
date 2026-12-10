namespace Pelihuone.Application.Access;

/// <summary>
/// Pyyntö estää käyttäjä aikavälille.
/// </summary>
/// <param name="UserId">Estettävä käyttäjä.</param>
/// <param name="Start">Alku.</param>
/// <param name="End">Loppu.</param>
/// <param name="Reason">Syy tai <c>null</c>.</param>
public sealed record SuspendCommand(Guid UserId, DateTimeOffset Start, DateTimeOffset End, string? Reason);
