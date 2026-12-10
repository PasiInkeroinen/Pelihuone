using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 009: Sisältö – säännöt, pelit, toiveet, vikailmoitukset ja tiedotteet. Kriteerit 1–18 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001 (säännöt versio 1).
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec009SisaltoTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec009SisaltoTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Saannot_Vierailija_VersioTekstiSijaintiJaDiscord()
    {
        // spec 009 kriteeri 1
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/saannot", null);
        JsonElement guidelines = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, guidelines.GetProperty("versio").GetInt32());
        Assert.Equal("Siivoa jälkesi ja kirjaa vika.", guidelines.GetProperty("teksti").GetString());
        Assert.Equal("Kampus, huone A123", guidelines.GetProperty("sijainti").GetString());
        Assert.Equal("https://discord.gg/pelihuone-testi", guidelines.GetProperty("discord").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Saannot_UusiVersio_VarausVaatiiHyvaksynnan()
    {
        // spec 009 kriteeri 2
        HttpResponseMessage response = await UpdateGuidelines(T900, "https://discord.gg/pelihuone");
        JsonElement guidelines = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, guidelines.GetProperty("versio").GetInt32());
        Assert.Equal("https://discord.gg/pelihuone", guidelines.GetProperty("discord").GetString());
        await ApiClient.AssertError(await Api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "saannot-hyvaksymatta");
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Saannot_HttpLinkki_HylkaaVirheellinenArvo()
    {
        // spec 009 kriteeri 3
        await ApiClient.AssertError(await UpdateGuidelines(T900, "http://discord.gg/pelihuone"), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Saannot_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 009 kriteeri 4
        await ApiClient.AssertError(await UpdateGuidelines(T123, "https://discord.gg/pelihuone"), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Peli_Admin_Lisataan()
    {
        // spec 009 kriteeri 5
        HttpResponseMessage response = await AddGame(T900, "Counter-Strike 2");
        JsonElement game = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Counter-Strike 2", game.GetProperty("nimi").GetString());
        Assert.Equal("Steam", game.GetProperty("asennukset")[0].GetProperty("palvelu").GetString());
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Pelit_Vierailija_AsennuksineenNimenMukaan()
    {
        // spec 009 kriteeri 6
        await AddGame(T900, "Rocket League");
        await AddGame(T900, "Counter-Strike 2");

        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/pelit", null);
        JsonElement[] games = (await ApiClient.Json(response)).EnumerateArray().ToArray();
        JsonElement installation = games[0].GetProperty("asennukset")[0];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Counter-Strike 2", "Rocket League"], games.Select(g => g.GetProperty("nimi").GetString()));
        Assert.Equal("pc", installation.GetProperty("alusta").GetString());
        Assert.Equal("Steam", installation.GetProperty("palvelu").GetString());
        Assert.True(installation.GetProperty("omaTili").GetBoolean());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Peli_TyhjaNimi_HylkaaVirheellinenArvo()
    {
        // spec 009 kriteeri 7
        await ApiClient.AssertError(await AddGame(T900, "  "), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Peli_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 009 kriteeri 8
        await ApiClient.AssertError(await AddGame(T123, "Counter-Strike 2"), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Toive_Opiskelija_NakyyNayttonimella()
    {
        // spec 009 kriteeri 9
        Assert.Equal(HttpStatusCode.Created, (await RequestGame(T123, "Rocket League")).StatusCode);

        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/pelitoiveet", T456);
        JsonElement request = Assert.Single((await ApiClient.Json(response)).GetProperty("kohteet").EnumerateArray());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Rocket League", request.GetProperty("peli").GetString());
        Assert.Equal("Pelaaja 123", request.GetProperty("toivoja").GetString());
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Toive_Vierailija_HylkaaKirjautuminenPuuttuu()
    {
        // spec 009 kriteeri 10
        await ApiClient.AssertError(await RequestGame(null, "Rocket League"), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Toive_Tyhja_HylkaaVirheellinenArvo()
    {
        // spec 009 kriteeri 11
        await ApiClient.AssertError(await RequestGame(T123, ""), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Vikailmoitus_Opiskelija_PisteenTilaEiMuutu()
    {
        // spec 009 kriteeri 12
        HttpResponseMessage response = await ReportFault(T123, "PC-4");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("PC-4", (await ApiClient.Json(response)).GetProperty("pelipiste").GetString());
        JsonElement[] stations = (await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/pelipisteet", null))).EnumerateArray().ToArray();
        Assert.Equal("kaytossa", stations.Single(s => s.GetProperty("tunnus").GetString() == "PC-4").GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Vikailmoitus_TuntematonPiste_HylkaaEiLoydy()
    {
        // spec 009 kriteeri 13
        await ApiClient.AssertError(await ReportFault(T123, "PC-9"), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Vikailmoitukset_VainAdmin_NakeeIlmoittajanNayttonimen()
    {
        // spec 009 kriteeri 14
        await ReportFault(T123, "PC-4");

        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/vikailmoitukset", T900);
        JsonElement report = Assert.Single((await ApiClient.Json(response)).GetProperty("kohteet").EnumerateArray());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Näppäimistö ei toimi", report.GetProperty("kuvaus").GetString());
        Assert.Equal("Pelaaja 123", report.GetProperty("ilmoittaja").GetString());
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/vikailmoitukset", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Tiedotteet_KaksiJulkaistu_UusinEnsin()
    {
        // spec 009 kriteeri 15
        await PublishTwoAsync();

        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/tiedotteet", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Turnaus perjantaina", "Uusi PC-7"], (await ApiClient.Json(response)).GetProperty("kohteet").EnumerateArray().Select(n => n.GetProperty("otsikko").GetString()));
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Tiedote_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 009 kriteeri 16
        await ApiClient.AssertError(await PublishNews(T123, "Uusi PC-7"), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Tiedotteet_Sivutus_ToinenSivuVanhempi()
    {
        // spec 009 kriteeri 17
        await PublishTwoAsync();

        JsonElement page = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/tiedotteet?sivu=2&koko=1", null));

        Assert.Equal("Uusi PC-7", Assert.Single(page.GetProperty("kohteet").EnumerateArray()).GetProperty("otsikko").GetString());
        Assert.Equal(2, page.GetProperty("sivu").GetInt32());
        Assert.Equal(1, page.GetProperty("koko").GetInt32());
        Assert.Equal(2, page.GetProperty("yhteensa").GetInt32());
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 009 kriteeri 18
        await Api.Send(HttpMethod.Get, "/api/v1/saannot", null);
        await UpdateGuidelines(T900, "https://discord.gg/pelihuone");
        await AddGame(T900, "Counter-Strike 2");
        await Api.Send(HttpMethod.Get, "/api/v1/pelit", null);
        await RequestGame(T123, "Rocket League");
        await Api.Send(HttpMethod.Get, "/api/v1/pelitoiveet", T123);
        await ReportFault(T123, "PC-4");
        await Api.Send(HttpMethod.Get, "/api/v1/vikailmoitukset", T900);
        await PublishTwoAsync();
        await Api.Send(HttpMethod.Get, "/api/v1/tiedotteet", null);

        AssertAllResponsesClean();
    }

    private Task<HttpResponseMessage> UpdateGuidelines(string token, string discord) =>
        Api.Send(HttpMethod.Put, "/api/v1/saannot", token, new { teksti = "Siivoa jälkesi. Max 4 h päivässä.", sijainti = "Kampus, huone A123", discord });

    private Task<HttpResponseMessage> AddGame(string token, string name) =>
        Api.Send(HttpMethod.Post, "/api/v1/pelit", token, new { nimi = name, asennukset = new[] { new { alusta = "pc", palvelu = "Steam", omaTili = true } } });

    private Task<HttpResponseMessage> RequestGame(string? token, string title) =>
        Api.Send(HttpMethod.Post, "/api/v1/pelitoiveet", token, new { peli = title, perustelu = "Hyvä moninpeli" });

    private Task<HttpResponseMessage> ReportFault(string token, string station) =>
        Api.Send(HttpMethod.Post, "/api/v1/vikailmoitukset", token, new { pelipiste = station, kuvaus = "Näppäimistö ei toimi" });

    private Task<HttpResponseMessage> PublishNews(string token, string title) =>
        Api.Send(HttpMethod.Post, "/api/v1/tiedotteet", token, new { otsikko = title, teksti = "Tervetuloa pelaamaan." });

    // Kello siirtyy julkaisujen välissä, jotta "uusin ensin" on yksiselitteinen.
    private async Task PublishTwoAsync()
    {
        Assert.Equal(HttpStatusCode.Created, (await PublishNews(T900, "Uusi PC-7")).StatusCode);
        Factory.Clock.Set(Times.Monday(8, 5));
        Assert.Equal(HttpStatusCode.Created, (await PublishNews(T900, "Turnaus perjantaina")).StatusCode);
    }
}
