using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Rooms;

/// <summary>
/// Pelipiste: yksi varattava kohde, PC tai konsoli. Tunnistetaan asiakkaan sanalla, esim. <c>PC-1</c> (domain.md, Arvo vai luku).
/// </summary>
public sealed class GamingStation
{
    private GamingStation(string code, Platform platform, Position? position)
    {
        Code = code;
        Platform = platform;
        Position = position;
        Status = StationStatus.InUse;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private GamingStation()
    {
        Code = null!;
    }

    /// <summary>Tunnus asiakkaan sanoin, esim. <c>PC-4</c>, <c>PS5</c>, <c>SWITCH</c>.</summary>
    public string Code { get; private set; }

    /// <summary>Alusta.</summary>
    public Platform Platform { get; private set; }

    /// <summary>Onko piste varattavissa.</summary>
    public StationStatus Status { get; private set; }

    /// <summary>Paikka huoneessa tai <c>null</c>, jos sitä ei ole merkitty.</summary>
    public Position? Position { get; private set; }

    /// <summary>
    /// Luo pelipisteen käyttöön.
    /// </summary>
    /// <param name="code">Tunnus, ei tyhjä, enintään 20 merkkiä.</param>
    /// <param name="platform">Alusta.</param>
    /// <param name="position">Sijainti tai <c>null</c>.</param>
    /// <returns>Pelipiste tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<GamingStation> Create(string code, Platform platform, Position? position)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
        {
            return Result<GamingStation>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Pelipisteen tunnus on 1–20 merkkiä."));
        }

        return Result<GamingStation>.Ok(new GamingStation(code.Trim(), platform, position));
    }

    /// <summary>
    /// Kertoo, voiko pisteen varata annetulla käyttötavalla. Toteuttaa säännöt 6 (vain käytössä oleva piste)
    /// ja 7 (Switchillä on käyttötapa, PS5 käyttää aina TV:tä, PC:llä ei ole käyttötapaa).
    /// </summary>
    /// <param name="mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>piste-ei-kaytossa</c> tai <c>virheellinen-kayttotapa</c>.</returns>
    public Result CanBook(SwitchMode? mode)
    {
        if (Status != StationStatus.InUse)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.StationNotInUse,
                $"{Code} ei ole nyt käytössä.",
                new Dictionary<string, string> { ["pelipiste"] = Code }));
        }

        bool modeFits = Platform switch
        {
            Platform.NintendoSwitch => mode is not null,
            _ => mode is null,
        };
        if (!modeFits)
        {
            return Result.Fail(new RuleViolation(
                RuleCodes.InvalidMode,
                Platform == Platform.NintendoSwitch
                    ? "Valitse Switchille käyttötapa: TV tai käsikonsoli."
                    : $"Käyttötapa valitaan vain Switchille, ei pisteelle {Code}.",
                new Dictionary<string, string> { ["pelipiste"] = Code }));
        }

        return Result.Ok();
    }

    /// <summary>
    /// Kertoo, käyttääkö varaus yhteistä TV:tä (sääntö 17): PS5 aina, Switch vain TV-tilassa.
    /// </summary>
    /// <param name="mode">Switch-varauksen käyttötapa tai <c>null</c>.</param>
    /// <returns>Tosi, jos varaus varaa TV:n.</returns>
    public bool UsesSharedTv(SwitchMode? mode) =>
        Platform == Platform.PlayStation5 || (Platform == Platform.NintendoSwitch && mode == SwitchMode.Tv);

    /// <summary>
    /// Asettaa pisteen tilan. Poistettu piste ei palaa käyttöön. Varaukset eivät muutu (havainnot.md, Oletukset).
    /// </summary>
    /// <param name="status">Uusi tila.</param>
    /// <returns>Onnistuminen tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result SetStatus(StationStatus status)
    {
        if (Status == StationStatus.Removed)
        {
            return Result.Fail(new RuleViolation(RuleCodes.InvalidValue, $"{Code} on poistettu, eikä sen tilaa voi muuttaa."));
        }

        Status = status;
        return Result.Ok();
    }

    /// <summary>
    /// Siirtää pisteen toiseen paikkaan huoneessa.
    /// </summary>
    /// <param name="position">Uusi sijainti.</param>
    /// <returns>Onnistuminen.</returns>
    public Result MoveTo(Position position)
    {
        Position = position;
        return Result.Ok();
    }
}
