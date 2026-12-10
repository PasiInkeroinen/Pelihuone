namespace Pelihuone.Application.Access;

/// <summary>
/// Voimassa oleva tai tuleva esto listausta varten (spec 014 kriteeri 4). Käyttäjä tunnisteena ja näyttönimenä.
/// </summary>
/// <param name="Id">Eston tunniste.</param>
/// <param name="UserId">Estetty käyttäjä.</param>
/// <param name="DisplayName">Estetyn näyttönimi tai <c>null</c>.</param>
/// <param name="Start">Alku.</param>
/// <param name="End">Loppu.</param>
/// <param name="Reason">Syy.</param>
public sealed record ActiveSuspensionView(Guid Id, Guid UserId, string? DisplayName, DateTimeOffset Start, DateTimeOffset End, string Reason);
