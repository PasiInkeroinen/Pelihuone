using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Pelipisteen testit: säännöt 6 (piste käytössä) ja 7 (käyttötapa) sekä yhteisen TV:n käyttö (sääntö 17).
/// </summary>
public sealed class GamingStationTests
{
    /// <summary>Huollossa olevaa pistettä ei voi varata.</summary>
    [Fact]
    public void VoiVarata_Huollossa_HylkaaPisteEiKaytossa()
    {
        // spec 001 kriteeri 24
        GamingStation station = Fixture.Station();
        station.SetStatus(StationStatus.Maintenance);

        Assert.Equal(RuleCodes.StationNotInUse, station.CanBook(null).Violation.Code);
    }

    /// <summary>Switch tarvitsee käyttötavan.</summary>
    [Fact]
    public void VoiVarata_SwitchIlmanKayttotapaa_HylkaaVirheellinenKayttotapa()
    {
        // spec 001 kriteeri 26
        GamingStation station = Fixture.Station("SWITCH", Platform.NintendoSwitch);

        Assert.Equal(RuleCodes.InvalidMode, station.CanBook(null).Violation.Code);
        Assert.True(station.CanBook(SwitchMode.Handheld).IsSuccess);
    }

    /// <summary>PC:lle ja PS5:lle ei anneta käyttötapaa.</summary>
    /// <param name="code">Pisteen tunnus.</param>
    /// <param name="platform">Alusta.</param>
    [Theory]
    [InlineData("PC-4", Platform.Pc)]
    [InlineData("PS5", Platform.PlayStation5)]
    public void VoiVarata_MuuKuinSwitchKayttotavalla_HylkaaVirheellinenKayttotapa(string code, Platform platform)
    {
        // spec 001 kriteeri 27
        GamingStation station = Fixture.Station(code, platform);

        Assert.Equal(RuleCodes.InvalidMode, station.CanBook(SwitchMode.Tv).Violation.Code);
        Assert.True(station.CanBook(null).IsSuccess);
    }

    /// <summary>PS5 käyttää aina TV:tä, Switch vain TV-tilassa, PC ei koskaan.</summary>
    /// <param name="platform">Alusta.</param>
    /// <param name="mode">Käyttötapa.</param>
    /// <param name="expected">Varaako TV:n.</param>
    [Theory]
    [InlineData(Platform.PlayStation5, null, true)]
    [InlineData(Platform.NintendoSwitch, SwitchMode.Tv, true)]
    [InlineData(Platform.NintendoSwitch, SwitchMode.Handheld, false)]
    [InlineData(Platform.Pc, null, false)]
    public void KayttaaTv_AlustaJaKayttotapa_KertooTvnVarauksen(Platform platform, SwitchMode? mode, bool expected)
    {
        // spec 001 kriteerit 28–31
        Assert.Equal(expected, Fixture.Station("X", platform).UsesSharedTv(mode));
    }

    /// <summary>Poistettu piste ei palaa käyttöön.</summary>
    [Fact]
    public void AsetaTila_Poistettu_EiPalaaKayttoon()
    {
        GamingStation station = Fixture.Station();
        station.SetStatus(StationStatus.Removed);

        Assert.True(station.SetStatus(StationStatus.InUse).IsFailure);
        Assert.Equal(StationStatus.Removed, station.Status);
    }

    /// <summary>Tyhjä tunnus hylätään.</summary>
    [Fact]
    public void Luo_TyhjaTunnus_HylkaaVirheellinenArvo()
    {
        Assert.Equal(RuleCodes.InvalidValue, GamingStation.Create(" ", Platform.Pc, null).Violation.Code);
    }
}
