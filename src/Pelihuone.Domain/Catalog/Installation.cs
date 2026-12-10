using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Asennus: millä alustalla peli on ja millä palvelulla ja tilillä sitä pelataan (tilaus X5: oma Steam, Battle.net, koulun tili).
/// </summary>
public sealed record Installation
{
    private Installation(Platform platform, string service, bool ownAccount)
    {
        Platform = platform;
        Service = service;
        OwnAccount = ownAccount;
    }

    /// <summary>Alusta.</summary>
    public Platform Platform { get; private init; }

    /// <summary>Palvelu, esim. Steam, Battle.net tai Epic.</summary>
    public string Service { get; private init; }

    /// <summary>Pelataanko omalla tilillä (tosi) vai koulun tilillä (epätosi).</summary>
    public bool OwnAccount { get; private init; }

    /// <summary>
    /// Luo asennuksen.
    /// </summary>
    /// <param name="platform">Alusta.</param>
    /// <param name="service">Palvelu, 1–50 merkkiä.</param>
    /// <param name="ownAccount">Omalla tilillä.</param>
    /// <returns>Asennus tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<Installation> Create(Platform platform, string service, bool ownAccount)
    {
        string trimmed = (service ?? string.Empty).Trim();
        if (trimmed.Length is < 1 or > 50)
        {
            return Result<Installation>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Palvelun nimi on 1–50 merkkiä."));
        }

        return Result<Installation>.Ok(new Installation(platform, trimmed, ownAccount));
    }
}
