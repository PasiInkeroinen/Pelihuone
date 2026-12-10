using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 014: Hallinnan täydennykset käyttöliittymää varten. Kriteerit 1–10 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001, peli "Counter-Strike 2" ja tiedote "Uusi PC-7".
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec014HallintaTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    private Guid _game;
    private Guid _news;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec014HallintaTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <inheritdoc />
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _game = await CreatedIdAsync(await Api.Send(HttpMethod.Post, "/api/v1/pelit", T900, new
        {
            nimi = "Counter-Strike 2",
            asennukset = new[] { new { alusta = "pc", palvelu = "Steam", omaTili = true } },
        }));
        _news = await CreatedIdAsync(await Api.Send(HttpMethod.Post, "/api/v1/tiedotteet", T900, new { otsikko = "Uusi PC-7", teksti = "Tervetuloa pelaamaan." }));
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Hae_Nayttonimella_LoytyyOpiskelijat()
    {
        // spec 014 kriteeri 1
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=Pelaaja", T900);
        JsonElement page = await ApiClient.Json(response);
        JsonElement[] users = page.GetProperty("kohteet").EnumerateArray().ToArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([Factory.User123, Factory.User456], users.Select(u => u.GetProperty("id").GetGuid()));
        Assert.Equal("Pelaaja 123", users[0].GetProperty("nayttonimi").GetString());
        Assert.Equal("opiskelija", users[0].GetProperty("rooli").GetString());
        Assert.False(users[0].TryGetProperty("estettyAsti", out _));
        Assert.Equal(2, page.GetProperty("yhteensa").GetInt32());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Hae_Osoitteella_EiPalautaOsoitetta()
    {
        // spec 014 kriteeri 2
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?sahkoposti=opiskelija123@example.test", T900);
        string body = await response.Content.ReadAsStringAsync();
        JsonElement unknown = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?sahkoposti=ei.ole@example.test", T900));

        Assert.Equal(Factory.User123, Assert.Single((await ApiClient.Json(response)).GetProperty("kohteet").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.DoesNotContain("@", body);
        Assert.Empty(unknown.GetProperty("kohteet").EnumerateArray());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Hae_OpiskelijaTaiIlmanEhtoa_Hylataan()
    {
        // spec 014 kriteeri 3
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=Pelaaja", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kayttajat", T900), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Estot_VoimassaNakyy_PoistettuEi()
    {
        // spec 014 kriteeri 4
        Guid active = await SuspendAsync(Factory.User456);
        Guid lifted = await SuspendAsync(Factory.User123);
        await Api.Send(HttpMethod.Delete, $"/api/v1/estot/{lifted}", T900);

        JsonElement suspension = Assert.Single((await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/estot", T900))).EnumerateArray());

        Assert.Equal(active, suspension.GetProperty("id").GetGuid());
        Assert.Equal(Factory.User456, suspension.GetProperty("kayttaja").GetProperty("id").GetGuid());
        Assert.Equal("Pelaaja 456", suspension.GetProperty("kayttaja").GetProperty("nayttonimi").GetString());
        Assert.Equal("2027-01-12T22:00:00Z", suspension.GetProperty("loppu").GetString());
        Assert.Equal("Sääntörikkomus", suspension.GetProperty("syy").GetString());
        JsonElement found = Assert.Single((await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=456", T900))).GetProperty("kohteet").EnumerateArray());
        Assert.Equal("2027-01-12T22:00:00Z", found.GetProperty("estettyAsti").GetString());
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Peli_MuokkaaJaPoista()
    {
        // spec 014 kriteeri 5
        HttpResponseMessage updated = await Api.Send(HttpMethod.Put, $"/api/v1/pelit/{_game}", T900, new
        {
            nimi = "CS2",
            kuvaus = "Taktinen räiskintä",
            asennukset = new[] { new { alusta = "pc", palvelu = "Steam", omaTili = false } },
        });
        JsonElement game = await ApiClient.Json(updated);

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("CS2", game.GetProperty("nimi").GetString());
        Assert.False(game.GetProperty("asennukset")[0].GetProperty("omaTili").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/pelit/{_game}", T900)).StatusCode);
        Assert.Empty((await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/pelit", null))).EnumerateArray());
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/pelit/{Guid.NewGuid()}", T900), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Tiedote_Poista()
    {
        // spec 014 kriteeri 6
        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/tiedotteet/{_news}", T900)).StatusCode);

        Assert.Empty((await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/tiedotteet", null))).GetProperty("kohteet").EnumerateArray());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Sisalto_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 014 kriteeri 7
        await ApiClient.AssertError(await Api.Send(HttpMethod.Put, $"/api/v1/pelit/{_game}", T123, new { nimi = "CS2" }), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/pelit/{_game}", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/tiedotteet/{_news}", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Paiva_VarauksenTunniste_VainAdminilleJaVaraajalle()
    {
        // spec 014 kriteeri 8
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal(booking, (await Pc4SlotAsync(T900)).GetProperty("varaus").GetGuid());
        Assert.Equal(booking, (await Pc4SlotAsync(T123)).GetProperty("varaus").GetGuid());
        Assert.False((await Pc4SlotAsync(T456)).TryGetProperty("varaus", out _));
        Assert.False((await Pc4SlotAsync(null)).TryGetProperty("varaus", out _));
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Varaus_AdminAvaaToisen_NakeeVaraajan()
    {
        // spec 014 kriteeri 9
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        JsonElement opened = await GetBookingAsync(T900, booking);

        Assert.Equal("Pelaaja 123", opened.GetProperty("varaaja").GetProperty("nayttonimi").GetString());
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 014 kriteeri 10
        await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=Pelaaja", T900);
        await Api.Send(HttpMethod.Get, "/api/v1/kayttajat?sahkoposti=opiskelija456@example.test", T900);
        await SuspendAsync(Factory.User456);
        await Api.Send(HttpMethod.Get, "/api/v1/estot", T900);
        await Api.Send(HttpMethod.Put, $"/api/v1/pelit/{_game}", T900, new { nimi = "CS2" });
        await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));
        await Pc4SlotAsync(T900);

        AssertAllResponsesClean();
    }

    private static async Task<Guid> CreatedIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("id").GetGuid();
    }

    private async Task<Guid> SuspendAsync(Guid userId) =>
        await CreatedIdAsync(await Api.Send(HttpMethod.Post, "/api/v1/estot", T900, new
        {
            kayttaja = userId,
            alku = Times.Iso(Times.Monday(8)),
            loppu = Times.Iso(Times.Local(2027, 1, 13, 0)),
            syy = "Sääntörikkomus",
        }));

    private async Task<JsonElement> Pc4SlotAsync(string? token)
    {
        JsonElement day = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/saatavuus?paiva=2027-01-11", token));
        return day.GetProperty("pelipisteet").EnumerateArray().Single(s => s.GetProperty("pelipiste").GetString() == "PC-4").GetProperty("varatut")[0];
    }
}
