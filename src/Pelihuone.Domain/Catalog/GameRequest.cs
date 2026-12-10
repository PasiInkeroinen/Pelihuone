using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Pelitoive toivelistalle (tilaus, Toivelista).
/// </summary>
public sealed class GameRequest
{
    private GameRequest(Guid id, Guid userId, string title, string reason, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Title = title;
        Reason = reason;
        CreatedAt = createdAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private GameRequest()
    {
        Title = null!;
        Reason = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Toivoja.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Toivottu peli.</summary>
    public string Title { get; private set; }

    /// <summary>Perustelu; voi olla tyhjä.</summary>
    public string Reason { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Luo toiveen.
    /// </summary>
    /// <param name="userId">Toivoja.</param>
    /// <param name="title">Peli, 1–100 merkkiä.</param>
    /// <param name="reason">Perustelu tai <c>null</c>, enintään 500 merkkiä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Toive tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<GameRequest> Create(Guid userId, string title, string? reason, DateTimeOffset now)
    {
        string trimmed = (title ?? string.Empty).Trim();
        string why = reason?.Trim() ?? string.Empty;
        if (trimmed.Length is < 1 or > 100 || why.Length > 500)
        {
            return Result<GameRequest>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Toivottu peli on 1–100 merkkiä ja perustelu enintään 500."));
        }

        return Result<GameRequest>.Ok(new GameRequest(Guid.NewGuid(), userId, trimmed, why, now));
    }
}
