using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 007: Pelipisteiden hallinta. Kriteerit 1–14 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec007PelipisteetTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec007PelipisteetTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Listaa_Vierailija_KahdeksanPistettaTunnuksenMukaan()
    {
        // spec 007 kriteeri 1
        JsonElement[] stations = await ListAsync();

        Assert.Equal(["PC-1", "PC-2", "PC-3", "PC-4", "PC-5", "PC-6", "PS5", "SWITCH"], stations.Select(s => s.GetProperty("tunnus").GetString()));
        Assert.All(stations, s => Assert.True(s.TryGetProperty("alusta", out _) && s.TryGetProperty("tila", out _)));

        // Sijainti puuttuu, kunnes admin merkitsee sen (kriteeri 8); tyhjät kentät jätetään pois.
        Assert.All(stations, s => Assert.False(s.TryGetProperty("sijainti", out _)));
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Lisaa_Admin_PisteVarattavissa()
    {
        // spec 007 kriteeri 2
        HttpResponseMessage response = await Add(T900, "PC-7", "pc");
        JsonElement added = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("PC-7", added.GetProperty("tunnus").GetString());
        Assert.Equal("kaytossa", added.GetProperty("tila").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-7", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Lisaa_TunnusKaytossa_HylkaaTunnusKaytossa()
    {
        // spec 007 kriteeri 3
        await ApiClient.AssertError(await Add(T900, "PC-4", "pc"), HttpStatusCode.Conflict, "tunnus-kaytossa");
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Lisaa_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 007 kriteeri 4
        await ApiClient.AssertError(await Add(T123, "PC-7", "pc"), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Lisaa_TuntematonAlusta_HylkaaVirheellinenPyynto()
    {
        // spec 007 kriteeri 5
        await ApiClient.AssertError(await Add(T900, "XBOX-1", "xbox"), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Huoltoon_UusiVarausHylataan_VanhaPysyy()
    {
        // spec 007 kriteeri 6
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        HttpResponseMessage response = await SetStatus("PC-4", "huollossa");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("huollossa", (await ApiClient.Json(response)).GetProperty("tila").GetString());
        await ApiClient.AssertError(await Api.Book(T456, "PC-4", Times.Monday(12), Times.Monday(13)), HttpStatusCode.UnprocessableEntity, "piste-ei-kaytossa");
        Assert.Equal("voimassa", (await GetBookingAsync(T123, booking)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task KayttoonTakaisin_VarausOnnistuu()
    {
        // spec 007 kriteeri 7
        await SetStatus("PC-4", "huollossa");

        Assert.Equal(HttpStatusCode.OK, (await SetStatus("PC-4", "kaytossa")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Siirra_SijaintiNakyyListassa()
    {
        // spec 007 kriteeri 8
        Assert.Equal(HttpStatusCode.OK, (await Move("PC-4", 2, 1)).StatusCode);

        JsonElement position = Station(await ListAsync(), "PC-4").GetProperty("sijainti");

        Assert.Equal(2, position.GetProperty("x").GetInt32());
        Assert.Equal(1, position.GetProperty("y").GetInt32());
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Siirra_NegatiivinenSijainti_HylkaaVirheellinenArvo()
    {
        // spec 007 kriteeri 9
        await ApiClient.AssertError(await Move("PC-4", -1, 1), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Poista_PuuttuuListastaEikaVarattavissa()
    {
        // spec 007 kriteeri 10
        Assert.Equal(HttpStatusCode.NoContent, (await Remove("PC-6")).StatusCode);

        Assert.DoesNotContain(await ListAsync(), s => s.GetProperty("tunnus").GetString() == "PC-6");
        await ApiClient.AssertError(await Api.Book(T123, "PC-6", Times.Monday(10), Times.Monday(11)), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Poista_TulevaVaraus_HylkaaPisteellaVarauksia()
    {
        // spec 007 kriteeri 11
        await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        await ApiClient.AssertError(await Remove("PC-4"), HttpStatusCode.Conflict, "pisteella-varauksia");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Poistettu_TilanMuutos_HylkaaEiLoydy()
    {
        // spec 007 kriteeri 12
        await Remove("PC-6");

        await ApiClient.AssertError(await SetStatus("PC-6", "kaytossa"), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task TuntematonTunnus_HylkaaEiLoydy()
    {
        // spec 007 kriteeri 13
        await ApiClient.AssertError(await SetStatus("PC-9", "huollossa"), HttpStatusCode.NotFound, "ei-loydy");
        await ApiClient.AssertError(await Move("PC-9", 0, 0), HttpStatusCode.NotFound, "ei-loydy");
        await ApiClient.AssertError(await Remove("PC-9"), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 007 kriteeri 14
        await ListAsync();
        await Add(T900, "PC-7", "pc");
        await SetStatus("PC-7", "huollossa");
        await Move("PC-7", 3, 0);
        await Remove("PC-7");

        AssertAllResponsesClean();
    }

    private static JsonElement Station(JsonElement[] stations, string code) =>
        stations.Single(s => s.GetProperty("tunnus").GetString() == code);

    private async Task<JsonElement[]> ListAsync()
    {
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/pelipisteet", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ApiClient.Json(response)).EnumerateArray().ToArray();
    }

    private Task<HttpResponseMessage> Add(string token, string code, string platform) =>
        Api.Send(HttpMethod.Post, "/api/v1/pelipisteet", token, new { tunnus = code, alusta = platform });

    private Task<HttpResponseMessage> SetStatus(string code, string status) =>
        Api.Send(HttpMethod.Patch, $"/api/v1/pelipisteet/{code}/tila", T900, new { tila = status });

    private Task<HttpResponseMessage> Move(string code, int x, int y) =>
        Api.Send(HttpMethod.Patch, $"/api/v1/pelipisteet/{code}/sijainti", T900, new { x, y });

    private Task<HttpResponseMessage> Remove(string code) =>
        Api.Send(HttpMethod.Delete, $"/api/v1/pelipisteet/{code}", T900);
}
