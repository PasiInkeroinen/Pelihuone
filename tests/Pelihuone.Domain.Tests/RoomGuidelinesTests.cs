using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Huoneen sääntöjen testit: sääntö 24 (jokainen muutos on uusi versio) ja Discord-linkki vain https-osoitteena.
/// </summary>
public sealed class RoomGuidelinesTests
{
    private static readonly Uri _discord = new("https://discord.gg/pelihuone");

    /// <summary>Ensimmäinen julkaisu on versio 1.</summary>
    [Fact]
    public void Luo_Ensimmainen_Versio1()
    {
        // spec 009 kriteeri 1
        RoomGuidelines guidelines = RoomGuidelines.Create(" Siivoa jälkesi. ", " Kampus, huone A123 ", _discord, Fixture.Now).Value;

        Assert.Equal(1, guidelines.Version);
        Assert.Equal("Siivoa jälkesi.", guidelines.Text);
        Assert.Equal("Kampus, huone A123", guidelines.Location);
        Assert.Equal(_discord, guidelines.DiscordLink);
    }

    /// <summary>Muutos julkaistaan seuraavana versiona; vanha versio ei muutu.</summary>
    [Fact]
    public void Uudista_Muutos_SeuraavaVersio()
    {
        // spec 009 kriteeri 2
        RoomGuidelines first = RoomGuidelines.Create("Siivoa jälkesi.", null, null, Fixture.Now).Value;

        RoomGuidelines second = first.Revise("Siivoa jälkesi. Max 4 h päivässä.", "Kampus", _discord, Fixture.Monday(9)).Value;

        Assert.Equal(2, second.Version);
        Assert.Equal(Fixture.Monday(9), second.PublishedAt);
        Assert.Equal(1, first.Version);
        Assert.Equal("Siivoa jälkesi.", first.Text);
    }

    /// <summary>Discord-linkki, joka ei ole https, hylätään.</summary>
    [Fact]
    public void Luo_HttpLinkki_HylkaaVirheellinenArvo()
    {
        // spec 009 kriteeri 3
        Result<RoomGuidelines> guidelines = RoomGuidelines.Create("Siivoa jälkesi.", null, new Uri("http://discord.gg/pelihuone"), Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, guidelines.Violation.Code);
    }

    /// <summary>Tyhjiä sääntöjä ei julkaista.</summary>
    [Fact]
    public void Luo_TyhjaTeksti_HylkaaVirheellinenArvo()
    {
        Result<RoomGuidelines> guidelines = RoomGuidelines.Create("  ", null, null, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, guidelines.Violation.Code);
    }

    /// <summary>Sijainti ja Discord-linkki voivat puuttua.</summary>
    [Fact]
    public void Luo_SijaintiJaLinkkiPuuttuvat_Onnistuu()
    {
        RoomGuidelines guidelines = RoomGuidelines.Create("Siivoa jälkesi.", null, null, Fixture.Now).Value;

        Assert.Equal(string.Empty, guidelines.Location);
        Assert.Null(guidelines.DiscordLink);
    }
}
