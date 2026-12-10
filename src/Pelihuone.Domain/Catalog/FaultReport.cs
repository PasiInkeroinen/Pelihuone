using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Vikailmoitus rikkinäisestä pelipisteestä (tilaus P3). Ei muuta pisteen tilaa; admin tekee sen (havainnot.md, X6).
/// </summary>
public sealed class FaultReport
{
    private FaultReport(Guid id, string stationCode, Guid userId, string description, DateTimeOffset createdAt)
    {
        Id = id;
        StationCode = stationCode;
        UserId = userId;
        Description = description;
        CreatedAt = createdAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private FaultReport()
    {
        StationCode = null!;
        Description = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pelipisteen tunnus.</summary>
    public string StationCode { get; private set; }

    /// <summary>Ilmoittaja.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Kuvaus viasta.</summary>
    public string Description { get; private set; }

    /// <summary>Luontihetki.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Luo vikailmoituksen.
    /// </summary>
    /// <param name="station">Pelipiste.</param>
    /// <param name="userId">Ilmoittaja.</param>
    /// <param name="description">Kuvaus, 1–1000 merkkiä.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Ilmoitus tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<FaultReport> Create(GamingStation station, Guid userId, string description, DateTimeOffset now)
    {
        string trimmed = (description ?? string.Empty).Trim();
        if (trimmed.Length is < 1 or > 1000)
        {
            return Result<FaultReport>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Kuvaus viasta on 1–1000 merkkiä."));
        }

        return Result<FaultReport>.Ok(new FaultReport(Guid.NewGuid(), station.Code, userId, trimmed, now));
    }
}
