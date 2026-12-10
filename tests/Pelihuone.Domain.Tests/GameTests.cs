using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Pelin ja sen asennusten testit: nimi ja palvelu ovat ei-tyhjiä ja rajatun mittaisia.
/// </summary>
public sealed class GameTests
{
    /// <summary>Peli luodaan asennuksineen; nimi siistitään.</summary>
    [Fact]
    public void Luo_NimiJaAsennus_Onnistuu()
    {
        // spec 009 kriteeri 5
        Installation steam = Installation.Create(Platform.Pc, " Steam ", true).Value;

        Game game = Game.Create(" Counter-Strike 2 ", null, [steam]).Value;

        Assert.Equal("Counter-Strike 2", game.Name);
        Assert.Equal(string.Empty, game.Description);
        Installation installation = Assert.Single(game.Installations);
        Assert.Equal(Platform.Pc, installation.Platform);
        Assert.Equal("Steam", installation.Service);
        Assert.True(installation.OwnAccount);
    }

    /// <summary>Peli voi olla ilman asennuksia.</summary>
    [Fact]
    public void Luo_EiAsennuksia_Onnistuu()
    {
        Game game = Game.Create("Rocket League", "Autopalloa", []).Value;

        Assert.Empty(game.Installations);
    }

    /// <summary>Tyhjä tai liian pitkä nimi hylätään.</summary>
    /// <param name="character">Nimen merkki.</param>
    /// <param name="length">Nimen pituus.</param>
    [Theory]
    [InlineData('a', 0)]
    [InlineData(' ', 3)]
    [InlineData('a', 101)]
    public void Luo_TyhjaTaiLiianPitkaNimi_HylkaaVirheellinenArvo(char character, int length)
    {
        // spec 009 kriteeri 7
        Result<Game> game = Game.Create(new string(character, length), null, []);

        Assert.Equal(RuleCodes.InvalidValue, game.Violation.Code);
    }

    /// <summary>Muokkaus korvaa nimen, kuvauksen ja asennukset; tyhjä nimi hylätään eikä muuta mitään.</summary>
    [Fact]
    public void Muokkaa_UudetTiedot_KorvaaKaiken()
    {
        // spec 014 kriteeri 5
        Game game = Game.Create("Counter-Strike 2", null, [Installation.Create(Platform.Pc, "Steam", true).Value]).Value;

        Result updated = game.Update(" CS2 ", "Taktinen räiskintä", [Installation.Create(Platform.Pc, "Steam", false).Value, Installation.Create(Platform.Pc, "Battle.net", true).Value]);
        Result rejected = game.Update(" ", null, []);

        Assert.True(updated.IsSuccess);
        Assert.Equal(RuleCodes.InvalidValue, rejected.Violation.Code);
        Assert.Equal("CS2", game.Name);
        Assert.Equal("Taktinen räiskintä", game.Description);
        Assert.Equal(["Steam", "Battle.net"], game.Installations.Select(i => i.Service));
    }

    /// <summary>Asennuksella on palvelu.</summary>
    [Fact]
    public void Asennus_TyhjaPalvelu_HylkaaVirheellinenArvo()
    {
        Result<Installation> installation = Installation.Create(Platform.PlayStation5, " ", false);

        Assert.Equal(RuleCodes.InvalidValue, installation.Violation.Code);
    }
}
