using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 012: Käyttöaste. Kriteerit 1–10 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001; 123:lla PC-4 ma 10.00–12.00; 456:lla PC-5 ma 10.00–11.00 ja peruttu PC-5 ti 10.00–11.00; tapahtuma ke 13.00–16.00.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec012KayttoasteTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    private const string Week = "/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-15";

    private Guid _pc4;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec012KayttoasteTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <inheritdoc />
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _pc4 = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(12));
        await BookIdAsync(T456, "PC-5", Times.Monday(10), Times.Monday(11));
        Guid cancelled = await BookIdAsync(T456, "PC-5", Times.Tuesday(10), Times.Tuesday(11));
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{cancelled}", T456);
        await Api.Send(HttpMethod.Post, "/api/v1/tapahtumat", T900, new
        {
            nimi = "Turnaus",
            kuvaus = "",
            alku = Times.Iso(Times.Local(2027, 1, 13, 13)),
            loppu = Times.Iso(Times.Local(2027, 1, 13, 16)),
        });
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Kayttoaste_Admin_KaikkiKentat()
    {
        // spec 012 kriteeri 1
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, Week, T900);
        JsonElement usage = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("2027-01-11", usage.GetProperty("alku").GetString());
        Assert.Equal("2027-01-15", usage.GetProperty("loppu").GetString());
        Assert.Equal(8, usage.GetProperty("pisteet").GetArrayLength());
        Assert.Equal(5, usage.GetProperty("paivat").GetArrayLength());
        Assert.Equal(2, usage.GetProperty("varauksia").GetInt32());
        Assert.Equal(["varaaja", "admin", "tapahtuma", "esto"], usage.GetProperty("perutut").EnumerateObject().Select(p => p.Name));
        Assert.True(usage.TryGetProperty("tapahtumat", out _));
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Kayttoaste_Pc4_ProsenttiAukioloajasta()
    {
        // spec 012 kriteeri 2
        JsonElement pc4 = Station(await UsageAsync(), "PC-4");

        Assert.Equal(120, pc4.GetProperty("varattu").GetInt32());
        Assert.Equal(2160, pc4.GetProperty("aukiolo").GetInt32());
        Assert.Equal(5.6m, pc4.GetProperty("kayttoaste").GetDecimal());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Kayttoaste_SuljettuPaiva_EiProsenttia()
    {
        // spec 012 kriteeri 3
        JsonElement friday = (await UsageAsync()).GetProperty("paivat").EnumerateArray().Single(d => d.GetProperty("paiva").GetString() == "2027-01-15");

        Assert.Equal(0, friday.GetProperty("aukiolo").GetInt32());
        Assert.False(friday.TryGetProperty("kayttoaste", out _));
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Kayttoaste_Peruttu_EiVarattuaMuttaSyittain()
    {
        // spec 012 kriteeri 4
        JsonElement usage = await UsageAsync();

        Assert.Equal(60, Station(usage, "PC-5").GetProperty("varattu").GetInt32());
        Assert.Equal(1, usage.GetProperty("perutut").GetProperty("varaaja").GetInt32());
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Kayttoaste_Tapahtuma_Erikseen()
    {
        // spec 012 kriteeri 5
        JsonElement usage = await UsageAsync();

        Assert.Equal(180, usage.GetProperty("tapahtumat").GetInt32());
        Assert.Equal(0, Station(usage, "PC-1").GetProperty("varattu").GetInt32());
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Kayttoaste_LopetettuEtuajassa_AlustaLopetukseen()
    {
        // spec 012 kriteeri 6
        Factory.Clock.Set(Times.Monday(11));
        Assert.Equal(HttpStatusCode.OK, (await Api.Send(HttpMethod.Post, $"/api/v1/varaukset/{_pc4}/lopetus", T123)).StatusCode);

        Assert.Equal(60, Station(await UsageAsync(), "PC-4").GetProperty("varattu").GetInt32());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Kayttoaste_VirheellinenJakso_Hylataan()
    {
        // spec 012 kriteeri 7
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-04-13", T900), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?alku=2027-01-15&loppu=2027-01-11", T900), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?loppu=2027-01-15", T900), HttpStatusCode.BadRequest, "virheellinen-pyynto");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?alku=11.1.2027&loppu=2027-01-15", T900), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Kayttoaste_OpiskelijaTaiVierailija_Hylataan()
    {
        // spec 012 kriteeri 8
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, Week, T123), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, Week, null), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Kayttoaste_AsetusMuuttuu_RajaMuuttuuIlmanKaannosta()
    {
        // spec 012 kriteeri 9
        Factory.Settings.UsagePeriodMaxDaysOverride = 7;

        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-18", T900), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
        Assert.Equal(HttpStatusCode.OK, (await Api.Send(HttpMethod.Get, "/api/v1/kayttoaste?alku=2027-01-11&loppu=2027-01-17", T900)).StatusCode);
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Vastaukset_Kaikki_EiNimiaSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 012 kriteeri 10
        string body = await (await Api.Send(HttpMethod.Get, Week, T900)).Content.ReadAsStringAsync();

        Assert.DoesNotContain("Pelaaja", body, StringComparison.Ordinal);
        AssertAllResponsesClean();
    }

    private static JsonElement Station(JsonElement usage, string code) =>
        usage.GetProperty("pisteet").EnumerateArray().Single(s => s.GetProperty("pelipiste").GetString() == code);

    private async Task<JsonElement> UsageAsync()
    {
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, Week, T900);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ApiClient.Json(response);
    }
}
