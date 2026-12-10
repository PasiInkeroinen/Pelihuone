using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Peli, jota pelihuoneessa voi pelata, ja sen asennukset (tilaus, Tieto tilasta).
/// </summary>
public sealed class Game
{
    private readonly List<Installation> _installations = [];

    private Game(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private Game()
    {
        Name = null!;
        Description = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Nimi.</summary>
    public string Name { get; private set; }

    /// <summary>Kuvaus; voi olla tyhjä.</summary>
    public string Description { get; private set; }

    /// <summary>Asennukset alustoittain.</summary>
    public IReadOnlyList<Installation> Installations => _installations;

    /// <summary>
    /// Luo pelin.
    /// </summary>
    /// <param name="name">Nimi, 1–100 merkkiä.</param>
    /// <param name="description">Kuvaus tai <c>null</c>.</param>
    /// <param name="installations">Asennukset.</param>
    /// <returns>Peli tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<Game> Create(string name, string? description, IEnumerable<Installation> installations)
    {
        Result<string> trimmed = ValidName(name);
        if (trimmed.IsFailure)
        {
            return Result<Game>.Fail(trimmed.Violation);
        }

        Game game = new(Guid.NewGuid(), trimmed.Value, description?.Trim() ?? string.Empty);
        game._installations.AddRange(installations);
        return Result<Game>.Ok(game);
    }

    /// <summary>
    /// Korvaa pelin nimen, kuvauksen ja asennukset (spec 014).
    /// </summary>
    /// <param name="name">Nimi, 1–100 merkkiä.</param>
    /// <param name="description">Kuvaus tai <c>null</c>.</param>
    /// <param name="installations">Uudet asennukset.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result Update(string name, string? description, IEnumerable<Installation> installations)
    {
        Result<string> trimmed = ValidName(name);
        if (trimmed.IsFailure)
        {
            return Result.Fail(trimmed.Violation);
        }

        Name = trimmed.Value;
        Description = description?.Trim() ?? string.Empty;
        _installations.Clear();
        _installations.AddRange(installations);
        return Result.Ok();
    }

    private static Result<string> ValidName(string name)
    {
        string trimmed = (name ?? string.Empty).Trim();
        return trimmed.Length is < 1 or > 100
            ? Result<string>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Pelin nimi on 1–100 merkkiä."))
            : Result<string>.Ok(trimmed);
    }
}
