namespace Pelihuone.Application.Access;

/// <summary>
/// Pyyntö hakea käyttäjiä. Joko näyttönimen osa tai sähköpostiosoite.
/// </summary>
/// <param name="Text">Näyttönimen osa tai <c>null</c>.</param>
/// <param name="Email">Sähköpostiosoite tai <c>null</c>.</param>
/// <param name="PageNumber">Sivu, alkaa 1:stä.</param>
/// <param name="PageSize">Sivun koko.</param>
public sealed record FindUsersQuery(string? Text, string? Email, int PageNumber, int PageSize);
