using Pelihuone.Domain.Users;

namespace Pelihuone.Application.Access;

/// <summary>
/// Käyttäjä hallintaa varten: tunniste, näyttönimi, rooli ja voimassa olevan eston loppu. Ei sähköpostia (kielto 8).
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="DisplayName">Näyttönimi tai <c>null</c>.</param>
/// <param name="Role">Rooli.</param>
/// <param name="SuspendedUntil">Voimassa olevan eston loppu tai <c>null</c>.</param>
public sealed record UserSummaryView(Guid Id, string? DisplayName, Role Role, DateTimeOffset? SuspendedUntil);
