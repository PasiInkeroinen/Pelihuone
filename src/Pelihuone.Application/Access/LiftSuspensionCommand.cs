namespace Pelihuone.Application.Access;

/// <summary>
/// Pyyntö poistaa esto.
/// </summary>
/// <param name="SuspensionId">Eston tunniste.</param>
public sealed record LiftSuspensionCommand(Guid SuspensionId);
