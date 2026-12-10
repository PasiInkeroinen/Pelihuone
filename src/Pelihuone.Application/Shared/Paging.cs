using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Shared;

/// <summary>
/// Sivutuksen raja (rajapinta.md, Paginaatio). Rajapinnan sopimus, ei varausasetus.
/// </summary>
internal static class Paging
{
    /// <summary>Sivun enimmäiskoko.</summary>
    internal const int MaxPageSize = 100;

    /// <summary>
    /// Tarkistaa sivun ja koon.
    /// </summary>
    /// <param name="pageNumber">Sivu, alkaa 1:stä.</param>
    /// <param name="pageSize">Koko, 1–100.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    internal static Result Check(int pageNumber, int pageSize) =>
        pageNumber < 1 || pageSize < 1 || pageSize > MaxPageSize
            ? Result.Fail(new RuleViolation(RuleCodes.InvalidValue, $"Sivu alkaa 1:stä ja sen koko on 1–{MaxPageSize}."))
            : Result.Ok();
}
