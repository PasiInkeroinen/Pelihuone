using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Vikailmoituksen testit: kuvaus on ei-tyhjä, eikä ilmoitus muuta pisteen tilaa (havainnot.md).
/// </summary>
public sealed class FaultReportTests
{
    /// <summary>Ilmoitus kirjataan pisteelle, ja piste pysyy käytössä.</summary>
    [Fact]
    public void Luo_Kuvaus_PisteenTilaEiMuutu()
    {
        // spec 009 kriteeri 12
        GamingStation station = Fixture.Station();

        FaultReport report = FaultReport.Create(station, Fixture.User123, " Näppäimistö ei toimi ", Fixture.Now).Value;

        Assert.Equal("PC-4", report.StationCode);
        Assert.Equal(Fixture.User123, report.UserId);
        Assert.Equal("Näppäimistö ei toimi", report.Description);
        Assert.Equal(Fixture.Now, report.CreatedAt);
        Assert.Equal(StationStatus.InUse, station.Status);
    }

    /// <summary>Tyhjä tai liian pitkä kuvaus hylätään.</summary>
    /// <param name="length">Kuvauksen pituus.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Luo_TyhjaTaiLiianPitkaKuvaus_HylkaaVirheellinenArvo(int length)
    {
        Result<FaultReport> report = FaultReport.Create(Fixture.Station(), Fixture.User123, new string('a', length), Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, report.Violation.Code);
    }
}
