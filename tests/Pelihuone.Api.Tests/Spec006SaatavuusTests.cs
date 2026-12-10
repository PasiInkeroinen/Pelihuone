using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Rooms;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 006: Saatavuus. Kriteerit 1–14 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001 ja käyttäjän 123 varaus PC-4 ma 10.00–11.00.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec006SaatavuusTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec006SaatavuusTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <inheritdoc />
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Nyt_KaikkiPisteet_Mukana()
    {
        // spec 006 kriteeri 1
        Factory.Clock.Set(Times.Monday(10, 15));

        JsonElement[] stations = await NowAsync(null);

        Assert.Equal(8, stations.Length);
        Assert.All(stations, s => Assert.True(s.TryGetProperty("alusta", out _) && s.TryGetProperty("tila", out _) && s.TryGetProperty("vapaa", out _)));
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Nyt_VarattuJaVapaa_AsakkaatAjat()
    {
        // spec 006 kriteeri 2
        Factory.Clock.Set(Times.Monday(10, 15));

        JsonElement[] stations = await NowAsync(null);

        Assert.Equal("2027-01-11T09:00:00Z", Station(stations, "PC-4").GetProperty("varattuAsti").GetString());
        Assert.True(Station(stations, "PC-5").GetProperty("vapaa").GetBoolean());
        Assert.Equal("2027-01-11T14:00:00Z", Station(stations, "PC-5").GetProperty("vapaaAsti").GetString());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Nyt_EnnenVarausta_VapaaVarauksenAlkuun()
    {
        // spec 006 kriteeri 3
        Factory.Clock.Set(Times.Monday(9));

        JsonElement pc4 = Station(await NowAsync(null), "PC-4");

        Assert.True(pc4.GetProperty("vapaa").GetBoolean());
        Assert.Equal("2027-01-11T08:00:00Z", pc4.GetProperty("vapaaAsti").GetString());
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Nyt_Huollossa_EiVapaa()
    {
        // spec 006 kriteeri 4
        await Factory.ChangeAsync(async db => (await db.Stations.SingleAsync(s => s.Code == "PC-3")).SetStatus(StationStatus.Maintenance));

        JsonElement pc3 = Station(await NowAsync(null), "PC-3");

        Assert.False(pc3.GetProperty("vapaa").GetBoolean());
        Assert.Equal("huollossa", pc3.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Nyt_EnnenAvausta_EiVapaita()
    {
        // spec 006 kriteeri 5
        Factory.Clock.Set(Times.Monday(6));

        Assert.All(await NowAsync(null), s => Assert.False(s.GetProperty("vapaa").GetBoolean()));
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Nyt_SwitchTvKaytossa_Ps5EiVapaa()
    {
        // spec 006 kriteeri 6
        await BookIdAsync(T456, "SWITCH", Times.Monday(10), Times.Monday(11), "tv");
        Factory.Clock.Set(Times.Monday(10, 15));

        Assert.False(Station(await NowAsync(null), "PS5").GetProperty("vapaa").GetBoolean());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Paiva_AukioloJaVaratutValit()
    {
        // spec 006 kriteeri 7
        JsonElement day = await DayAsync(null, "2027-01-11");
        JsonElement slot = Station(day.GetProperty("pelipisteet").EnumerateArray().ToArray(), "PC-4").GetProperty("varatut")[0];

        Assert.Equal("2027-01-11T05:00:00Z", day.GetProperty("aukeaa").GetString());
        Assert.Equal("2027-01-11T14:00:00Z", day.GetProperty("sulkeutuu").GetString());
        Assert.Equal("2027-01-11T08:00:00Z", slot.GetProperty("alku").GetString());
        Assert.Equal("2027-01-11T09:00:00Z", slot.GetProperty("loppu").GetString());
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Paiva_NimiVainKirjautuneelle()
    {
        // spec 006 kriteeri 8
        JsonElement visitorSlot = Pc4Slot(await DayAsync(null, "2027-01-11"));
        JsonElement studentSlot = Pc4Slot(await DayAsync(T456, "2027-01-11"));

        Assert.False(visitorSlot.TryGetProperty("nayttonimi", out _));
        Assert.Equal("Pelaaja 123", studentSlot.GetProperty("nayttonimi").GetString());
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Paiva_PeruttuVaraus_EiNay()
    {
        // spec 006 kriteeri 9
        Guid cancelled = await BookIdAsync(T456, "PC-5", Times.Monday(12), Times.Monday(13));
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{cancelled}", T456);

        JsonElement pc5 = Station((await DayAsync(null, "2027-01-11")).GetProperty("pelipisteet").EnumerateArray().ToArray(), "PC-5");

        Assert.Empty(pc5.GetProperty("varatut").EnumerateArray());
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Paiva_Lauantai_EiAukioloaikaa()
    {
        // spec 006 kriteeri 10
        JsonElement saturday = await DayAsync(null, "2027-01-16");

        Assert.False(saturday.TryGetProperty("aukeaa", out _));
        Assert.False(saturday.TryGetProperty("sulkeutuu", out _));
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Paiva_Tapahtuma_Listassa()
    {
        // spec 006 kriteeri 11
        await Api.Organize(T900, Times.Monday(13), Times.Monday(16));

        Assert.Equal("Turnaus", (await DayAsync(null, "2027-01-11")).GetProperty("tapahtumat")[0].GetProperty("nimi").GetString());
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Paiva_PuuttuvaTaiVaaraMuoto_HylkaaVirheellinenPyynto()
    {
        // spec 006 kriteeri 12
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/saatavuus", null), HttpStatusCode.BadRequest, "virheellinen-pyynto");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/saatavuus?paiva=11.1.2027", null), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 006 kriteeri 13
        await NowAsync(T123);
        await DayAsync(T456, "2027-01-11");

        AssertAllResponsesClean();
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Paiva_AikaisinAlku_KellostaJaAikayksikosta()
    {
        // spec 006 kriteeri 14
        Factory.Clock.Set(Times.Monday(8, 7));
        Assert.Equal("2027-01-11T06:15:00Z", await EarliestStartAsync("2027-01-11"));

        Factory.Clock.Set(Times.Monday(8, 15));
        Assert.Equal("2027-01-11T06:15:00Z", await EarliestStartAsync("2027-01-11"));

        HttpResponseMessage set = await Api.Send(HttpMethod.Put, "/api/v1/asetukset/varausasetukset", T900, new
        {
            aikayksikko = 30,
            vahimmaiskesto = 30,
            enimmaiskesto = 240,
            paivakiintio = 240,
            varaushorisonttiPaivina = 60,
        });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);

        Factory.Clock.Set(Times.Monday(8, 7));
        Assert.Equal("2027-01-11T06:30:00Z", await EarliestStartAsync("2027-01-11"));
        Assert.Equal("2027-01-11T06:30:00Z", await EarliestStartAsync("2027-01-12"));
    }

    private async Task<string?> EarliestStartAsync(string day) =>
        (await DayAsync(null, day)).GetProperty("aikaisinAlku").GetString();

    private static JsonElement Station(JsonElement[] stations, string code) =>
        stations.Single(s => s.GetProperty("pelipiste").GetString() == code);

    private static JsonElement Pc4Slot(JsonElement day) =>
        Station(day.GetProperty("pelipisteet").EnumerateArray().ToArray(), "PC-4").GetProperty("varatut")[0];

    private async Task<JsonElement[]> NowAsync(string? token)
    {
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/saatavuus/nyt", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ApiClient.Json(response)).EnumerateArray().ToArray();
    }

    private async Task<JsonElement> DayAsync(string? token, string day) =>
        await ApiClient.Json(await Api.Send(HttpMethod.Get, $"/api/v1/saatavuus?paiva={day}", token));
}
