using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 001: Varaa pelipiste. Kriteerit 1–50 HTTP:llä SQLitea vasten, kriteerinumeron järjestyksessä.
/// Jokainen kriteeri alkaa specin lähtötilasta.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec001VaraaPelipisteTests : IClassFixture<PelihuoneApiFactory>, IAsyncLifetime
{
    private readonly PelihuoneApiFactory _factory;
    private readonly ApiClient _api;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec001VaraaPelipisteTests(PelihuoneApiFactory factory)
    {
        _factory = factory;
        _api = new ApiClient(factory.CreateRecordingClient());
    }

    private string T123 => _factory.Token123;

    private string T456 => _factory.Token456;

    private string T900 => _factory.Token900;

    /// <inheritdoc />
    public Task InitializeAsync() => _factory.ResetAsync();

    /// <inheritdoc />
    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Varaa_VapaaPiste_Luodaan()
    {
        // spec 001 kriteeri 1
        HttpResponseMessage response = await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));
        JsonElement booking = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("PC-4", booking.GetProperty("pelipiste").GetString());
        Assert.Equal("2027-01-11T08:00:00Z", booking.GetProperty("alku").GetString());
        Assert.Equal("2027-01-11T09:00:00Z", booking.GetProperty("loppu").GetString());
        Assert.Equal("voimassa", booking.GetProperty("tila").GetString());
        Assert.Equal(_factory.User123, booking.GetProperty("varaaja").GetProperty("id").GetGuid());
        Assert.Equal("Pelaaja 123", booking.GetProperty("varaaja").GetProperty("nayttonimi").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Varaa_OsittainPaallekkainen_HylkaaPaallekkainenVaraus()
    {
        // spec 001 kriteeri 2
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        JsonElement error = await ApiClient.AssertError(await _api.Book(T456, "PC-4", Times.Monday(10, 30), Times.Monday(11, 30)), HttpStatusCode.Conflict, "paallekkainen-varaus");

        Assert.Equal("PC-4", error.GetProperty("tiedot").GetProperty("pelipiste").GetString());
        Assert.Equal("2027-01-11T08:00:00Z", error.GetProperty("tiedot").GetProperty("alku").GetString());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Varaa_AlkaaKunEdellinenPaattyy_Luodaan()
    {
        // spec 001 kriteeri 3
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "PC-4", Times.Monday(11), Times.Monday(12))).StatusCode);
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Varaa_PaattyyKunSeuraavaAlkaa_Luodaan()
    {
        // spec 001 kriteeri 4
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "PC-4", Times.Monday(9), Times.Monday(10))).StatusCode);
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Varaa_KattaaVarauksen_HylkaaPaallekkainenVaraus()
    {
        // spec 001 kriteeri 5
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        await ApiClient.AssertError(await _api.Book(T456, "PC-4", Times.Monday(9), Times.Monday(12)), HttpStatusCode.Conflict, "paallekkainen-varaus");
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Varaa_EriPisteSamaAika_Luodaan()
    {
        // spec 001 kriteeri 6
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "PC-5", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Varaa_AlkuEiAikayksikonRajalla_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 7
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10, 10), Times.Monday(11, 10)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Varaa_LoppuEnnenAlkua_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 8
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(11), Times.Monday(10)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Varaa_TyhjaVali_HylkaaVirheellinenAikavali()
    {
        // spec 001 kriteeri 9
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(10)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Varaa_AlkaaEnnenAvausta_HylkaaSuljettu()
    {
        // spec 001 kriteeri 10
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(6, 45), Times.Monday(7, 45)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Varaa_PaattyySulkemisenJalkeen_HylkaaSuljettu()
    {
        // spec 001 kriteeri 11
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(15, 30), Times.Monday(16, 30)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Varaa_PaattyySulkemishetkella_Luodaan()
    {
        // spec 001 kriteeri 12
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Monday(15), Times.Monday(16))).StatusCode);
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Varaa_Lauantai_HylkaaSuljettu()
    {
        // spec 001 kriteeri 13
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Local(2027, 1, 16, 10), Times.Local(2027, 1, 16, 11)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Varaa_SuljettuPoikkeuspaiva_HylkaaSuljettu()
    {
        // spec 001 kriteeri 14
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Local(2027, 1, 15, 10), Times.Local(2027, 1, 15, 11)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Varaa_KesaajanJalkeenKlo7_Luodaan()
    {
        // spec 001 kriteeri 15
        await _factory.MoveClockAsync(Times.Local(2027, 3, 29, 6));

        HttpResponseMessage response = await _api.Book(T123, "PC-4", Times.Local(2027, 3, 29, 7), Times.Local(2027, 3, 29, 8));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("2027-03-29T04:00:00Z", (await ApiClient.Json(response)).GetProperty("alku").GetString());
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Varaa_15Minuuttia_HylkaaLiianLyhyt()
    {
        // spec 001 kriteeri 16
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(10, 15)), HttpStatusCode.UnprocessableEntity, "liian-lyhyt");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Varaa_30Minuuttia_Luodaan()
    {
        // spec 001 kriteeri 17
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(10, 30))).StatusCode);
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Varaa_4Tuntia_Luodaan()
    {
        // spec 001 kriteeri 18
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(14))).StatusCode);
    }

    /// <summary>Kriteeri 19.</summary>
    [Fact]
    [Criterion(19)]
    public async Task Varaa_4Tuntia15Minuuttia_HylkaaLiianPitka()
    {
        // spec 001 kriteeri 19
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(14, 15)), HttpStatusCode.UnprocessableEntity, "liian-pitka");
    }

    /// <summary>Kriteeri 20.</summary>
    [Fact]
    [Criterion(20)]
    public async Task Varaa_AlkuOhi_HylkaaMenneisyydessa()
    {
        // spec 001 kriteeri 20
        _factory.Clock.Set(Times.Monday(8, 15));

        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(8), Times.Monday(9)), HttpStatusCode.UnprocessableEntity, "menneisyydessa");
    }

    /// <summary>Kriteeri 21.</summary>
    [Fact]
    [Criterion(21)]
    public async Task Varaa_AlkaaHeti_Luodaan()
    {
        // spec 001 kriteeri 21
        _factory.Clock.Set(Times.Monday(8, 15));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Monday(8, 15), Times.Monday(9, 15))).StatusCode);
    }

    /// <summary>Kriteeri 22.</summary>
    [Fact]
    [Criterion(22)]
    public async Task Varaa_56PaivanPaahan_Luodaan()
    {
        // spec 001 kriteeri 22
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Local(2027, 3, 8, 10), Times.Local(2027, 3, 8, 11))).StatusCode);
    }

    /// <summary>Kriteeri 23.</summary>
    [Fact]
    [Criterion(23)]
    public async Task Varaa_YliHorisontin_HylkaaLiianKaukana()
    {
        // spec 001 kriteeri 23
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Local(2027, 3, 16, 10), Times.Local(2027, 3, 16, 11)), HttpStatusCode.UnprocessableEntity, "liian-kaukana");
    }

    /// <summary>Kriteeri 24.</summary>
    [Fact]
    [Criterion(24)]
    public async Task Varaa_PisteHuollossa_HylkaaPisteEiKaytossa()
    {
        // spec 001 kriteeri 24
        await _factory.ChangeAsync(async db => (await db.Stations.SingleAsync(s => s.Code == "PC-4")).SetStatus(StationStatus.Maintenance));

        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "piste-ei-kaytossa");
    }

    /// <summary>Kriteeri 25.</summary>
    [Fact]
    [Criterion(25)]
    public async Task Varaa_TuntematonPiste_HylkaaEiLoydy()
    {
        // spec 001 kriteeri 25
        await ApiClient.AssertError(await _api.Book(T123, "PC-9", Times.Monday(10), Times.Monday(11)), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 26.</summary>
    [Fact]
    [Criterion(26)]
    public async Task Varaa_SwitchIlmanKayttotapaa_HylkaaVirheellinenKayttotapa()
    {
        // spec 001 kriteeri 26
        await ApiClient.AssertError(await _api.Book(T123, "SWITCH", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "virheellinen-kayttotapa");
    }

    /// <summary>Kriteeri 27.</summary>
    [Fact]
    [Criterion(27)]
    public async Task Varaa_PcKayttotavalla_HylkaaVirheellinenKayttotapa()
    {
        // spec 001 kriteeri 27
        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11), "tv"), HttpStatusCode.UnprocessableEntity, "virheellinen-kayttotapa");
    }

    /// <summary>Kriteeri 28.</summary>
    [Fact]
    [Criterion(28)]
    public async Task Varaa_SwitchTvPs5nPaalle_HylkaaTvVarattu()
    {
        // spec 001 kriteeri 28
        await _api.Book(T123, "PS5", Times.Monday(10), Times.Monday(11));

        await ApiClient.AssertError(await _api.Book(T456, "SWITCH", Times.Monday(10, 30), Times.Monday(11, 30), "tv"), HttpStatusCode.Conflict, "tv-varattu");
    }

    /// <summary>Kriteeri 29.</summary>
    [Fact]
    [Criterion(29)]
    public async Task Varaa_SwitchKasikonsoliPs5nAikana_Luodaan()
    {
        // spec 001 kriteeri 29
        await _api.Book(T123, "PS5", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "SWITCH", Times.Monday(10, 30), Times.Monday(11, 30), "kasikonsoli")).StatusCode);
    }

    /// <summary>Kriteeri 30.</summary>
    [Fact]
    [Criterion(30)]
    public async Task Varaa_SwitchTvPs5nPeraan_Luodaan()
    {
        // spec 001 kriteeri 30
        await _api.Book(T123, "PS5", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "SWITCH", Times.Monday(11), Times.Monday(12), "tv")).StatusCode);
    }

    /// <summary>Kriteeri 31.</summary>
    [Fact]
    [Criterion(31)]
    public async Task Varaa_Ps5SwitchTvnPaalle_HylkaaTvVarattu()
    {
        // spec 001 kriteeri 31
        await _api.Book(T456, "SWITCH", Times.Monday(10), Times.Monday(11), "tv");

        await ApiClient.AssertError(await _api.Book(T123, "PS5", Times.Monday(10, 30), Times.Monday(11, 30)), HttpStatusCode.Conflict, "tv-varattu");
    }

    /// <summary>Kriteeri 32.</summary>
    [Fact]
    [Criterion(32)]
    public async Task Varaa_TapahtumanAjalle_HylkaaTapahtumaKaynnissa()
    {
        // spec 001 kriteeri 32
        await _api.Organize(T900, Times.Monday(13), Times.Monday(16));

        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Monday(12, 30), Times.Monday(13, 30)), HttpStatusCode.Conflict, "tapahtuma-kaynnissa");
    }

    /// <summary>Kriteeri 33.</summary>
    [Fact]
    [Criterion(33)]
    public async Task Varaa_EnnenTapahtumaa_Luodaan()
    {
        // spec 001 kriteeri 33
        await _api.Organize(T900, Times.Monday(13), Times.Monday(16));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Monday(12), Times.Monday(13))).StatusCode);
    }

    /// <summary>Kriteeri 34.</summary>
    [Fact]
    [Criterion(34)]
    public async Task Varaa_ViidesPuolituntinen_HylkaaPaivakiintioTaynna()
    {
        // spec 001 kriteeri 34
        await BookFourHoursAsync();

        JsonElement error = await ApiClient.AssertError(await _api.Book(T123, "PC-3", Times.Monday(12), Times.Monday(12, 30)), HttpStatusCode.Conflict, "paivakiintio-taynna");

        Assert.Equal("240", error.GetProperty("tiedot").GetProperty("kaytetty").GetString());
        Assert.Equal("240", error.GetProperty("tiedot").GetProperty("kiintio").GetString());
    }

    /// <summary>Kriteeri 35.</summary>
    [Fact]
    [Criterion(35)]
    public async Task KaytettyAika_PaallekkaisetEriPisteille_UnioniKerran()
    {
        // spec 001 kriteeri 35
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-1", Times.Monday(10), Times.Monday(12))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-2", Times.Monday(11), Times.Monday(13))).StatusCode);

        JsonElement used = await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/kaytetty-aika?paiva=2027-01-11", T123));

        Assert.Equal(180, used.GetProperty("kaytetty").GetInt32());
        Assert.Equal(60, used.GetProperty("jaljella").GetInt32());
    }

    /// <summary>Kriteeri 36.</summary>
    [Fact]
    [Criterion(36)]
    public async Task Varaa_UnioninJalkeenNeljasTunti_ViidesHylataan()
    {
        // spec 001 kriteeri 36
        await _api.Book(T123, "PC-1", Times.Monday(10), Times.Monday(12));
        await _api.Book(T123, "PC-2", Times.Monday(11), Times.Monday(13));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-3", Times.Monday(13), Times.Monday(14))).StatusCode);
        await ApiClient.AssertError(await _api.Book(T123, "PC-3", Times.Monday(14), Times.Monday(14, 30)), HttpStatusCode.Conflict, "paivakiintio-taynna");
    }

    /// <summary>Kriteeri 37.</summary>
    [Fact]
    [Criterion(37)]
    public async Task Peru_VarausPerutaan_KiintioPalautuu()
    {
        // spec 001 kriteeri 37
        Guid second = await BookFourHoursAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{second}", T123)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-3", Times.Monday(12), Times.Monday(12, 30))).StatusCode);
    }

    /// <summary>Kriteeri 38.</summary>
    [Fact]
    [Criterion(38)]
    public async Task Varaa_SeuraavaPaiva_OmaKiintio()
    {
        // spec 001 kriteeri 38
        await BookFourHoursAsync();

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-3", Times.Tuesday(10), Times.Tuesday(12))).StatusCode);
    }

    /// <summary>Kriteeri 39.</summary>
    [Fact]
    [Criterion(39)]
    public async Task Varaa_Estetty_HylkaaKayttajaEstetty()
    {
        // spec 001 kriteeri 39
        await SuspendUser456Async();

        JsonElement error = await ApiClient.AssertError(await _api.Book(T456, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.Forbidden, "kayttaja-estetty");

        Assert.Equal("2027-01-12T22:00:00Z", error.GetProperty("tiedot").GetProperty("estoPaattyy").GetString());
    }

    /// <summary>Kriteeri 40.</summary>
    [Fact]
    [Criterion(40)]
    public async Task Varaa_EstonPaatyttya_Luodaan()
    {
        // spec 001 kriteeri 40
        await SuspendUser456Async();
        await _factory.MoveClockAsync(Times.Local(2027, 1, 13, 8));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T456, "PC-4", Times.Local(2027, 1, 13, 10), Times.Local(2027, 1, 13, 11))).StatusCode);
    }

    /// <summary>Kriteeri 41.</summary>
    [Fact]
    [Criterion(41)]
    public async Task Varaa_IlmanIstuntoa_HylkaaKirjautuminenPuuttuu()
    {
        // spec 001 kriteeri 41
        await ApiClient.AssertError(await _api.Book(null, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 42.</summary>
    [Fact]
    [Criterion(42)]
    public async Task Varaa_KaksiPyyntoaYhtaAikaa_YksiVaraus()
    {
        // spec 001 kriteeri 42; ADR 0002
        HttpResponseMessage[] responses = await Task.WhenAll(
            _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11)),
            _api.Book(T456, "PC-4", Times.Monday(10), Times.Monday(11)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, await _factory.ReadAsync(db => db.Bookings.CountAsync()));
    }

    /// <summary>Kriteeri 43.</summary>
    [Fact]
    [Criterion(43)]
    public async Task Varaa_Istunto25TuntiaKayttamatta_HylkaaIstuntoVanhentunut()
    {
        // spec 001 kriteeri 43
        _factory.Clock.Set(Times.Monday(8).AddHours(25));

        await ApiClient.AssertError(await _api.Book(T123, "PC-4", Times.Tuesday(10), Times.Tuesday(11)), HttpStatusCode.Unauthorized, "istunto-vanhentunut");
    }

    /// <summary>Kriteeri 44.</summary>
    [Fact]
    [Criterion(44)]
    public async Task Varaa_IlmanNayttonimea_HylkaaNayttonimiPuuttuu()
    {
        // spec 001 kriteeri 44: käyttäjä 456 ilman näyttönimeä on oma testikäyttäjänsä
        await _factory.AddUserAsync("nimeton456@example.test", Role.Student, null, "testi-istunto-nimeton");

        await ApiClient.AssertError(await _api.Book("testi-istunto-nimeton", "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "nayttonimi-puuttuu");
    }

    /// <summary>Kriteeri 45.</summary>
    [Fact]
    [Criterion(45)]
    public async Task Varaa_SaannotHyvaksymatta_HylkaaSaannotHyvaksymatta()
    {
        // spec 001 kriteeri 45
        await _factory.AddUserAsync("uusi456@example.test", Role.Student, "Uusi 456", "testi-istunto-uusi", acceptGuidelines: false);

        await ApiClient.AssertError(await _api.Book("testi-istunto-uusi", "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "saannot-hyvaksymatta");
    }

    /// <summary>Kriteeri 46.</summary>
    [Fact]
    [Criterion(46)]
    public async Task Varaa_RikkinainenPyynto_HylkaaVirheellinenPyynto()
    {
        // spec 001 kriteeri 46
        HttpResponseMessage missingEnd = await _api.SendRaw(HttpMethod.Post, "/api/v1/varaukset", T123, """{ "pelipiste": "PC-4", "alku": "2027-01-11T10:00:00+02:00" }""");
        HttpResponseMessage noZone = await _api.SendRaw(HttpMethod.Post, "/api/v1/varaukset", T123, """{ "pelipiste": "PC-4", "alku": "2027-01-11T10:00:00", "loppu": "2027-01-11T11:00:00" }""");
        HttpResponseMessage notJson = await _api.SendRaw(HttpMethod.Post, "/api/v1/varaukset", T123, "{ pelipiste: ");

        await ApiClient.AssertError(missingEnd, HttpStatusCode.BadRequest, "virheellinen-pyynto");
        await ApiClient.AssertError(noZone, HttpStatusCode.BadRequest, "virheellinen-pyynto");
        await ApiClient.AssertError(notJson, HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 47.</summary>
    [Fact]
    [Criterion(47)]
    public async Task Varaa_Admin_SamatSaannot()
    {
        // spec 001 kriteeri 47
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T900, "PC-4", Times.Monday(10), Times.Monday(14))).StatusCode);
        await ApiClient.AssertError(await _api.Book(T900, "PC-5", Times.Monday(14), Times.Monday(14, 30)), HttpStatusCode.Conflict, "paivakiintio-taynna");
    }

    /// <summary>Kriteeri 48.</summary>
    [Fact]
    [Criterion(48)]
    public async Task SaatavuusNyt_Vierailija_VarattuIlmanNimea()
    {
        // spec 001 kriteeri 48
        await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11));
        _factory.Clock.Set(Times.Monday(10, 15));

        HttpResponseMessage response = await _api.Send(HttpMethod.Get, "/api/v1/saatavuus/nyt", null);
        JsonElement[] stations = (await ApiClient.Json(response)).EnumerateArray().ToArray();
        JsonElement pc4 = stations.Single(s => s.GetProperty("pelipiste").GetString() == "PC-4");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(pc4.GetProperty("vapaa").GetBoolean());
        Assert.Equal("2027-01-11T09:00:00Z", pc4.GetProperty("varattuAsti").GetString());
        Assert.False(pc4.TryGetProperty("nayttonimi", out _));
        Assert.DoesNotContain("Pelaaja", await response.Content.ReadAsStringAsync());
        Assert.All(stations.Where(s => s.GetProperty("pelipiste").GetString() != "PC-4"), s => Assert.True(s.GetProperty("vapaa").GetBoolean()));
    }

    /// <summary>Kriteeri 49.</summary>
    [Fact]
    [Criterion(49)]
    public async Task Saatavuus_KirjautunutNakeeNimen_VarausVainOmalleJaAdminille()
    {
        // spec 001 kriteeri 49
        Guid id = (await ApiClient.Json(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11)))).GetProperty("id").GetGuid();

        JsonElement day = await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/saatavuus?paiva=2027-01-11", T456));
        JsonElement pc4 = day.GetProperty("pelipisteet").EnumerateArray().Single(s => s.GetProperty("pelipiste").GetString() == "PC-4");

        Assert.Equal("Pelaaja 123", pc4.GetProperty("varatut")[0].GetProperty("nayttonimi").GetString());
        await ApiClient.AssertError(await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{id}", T456), HttpStatusCode.Forbidden, "ei-oikeutta");
        Assert.Equal(HttpStatusCode.OK, (await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{id}", T900)).StatusCode);
    }

    /// <summary>Kriteeri 50.</summary>
    [Fact]
    [Criterion(50)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 001 kriteeri 50: käydään läpi tämän specin kaikki vastaukset, myös tämän testin omat.
        Guid id = (await ApiClient.Json(await _api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(11)))).GetProperty("id").GetGuid();
        await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{id}", T123);
        await _api.Send(HttpMethod.Get, "/api/v1/saatavuus?paiva=2027-01-11", T456);
        await _api.Send(HttpMethod.Get, "/api/v1/saatavuus/nyt", T900);
        await _api.Book(T456, "PC-4", Times.Monday(10), Times.Monday(11));
        await _api.Book("vaara-istunto", "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.NotEmpty(_factory.ResponseBodies);
        Assert.All(_factory.ResponseBodies, Privacy.AssertClean);
    }

    private async Task<Guid> BookFourHoursAsync()
    {
        await _api.Book(T123, "PC-1", Times.Monday(8), Times.Monday(10));
        HttpResponseMessage second = await _api.Book(T123, "PC-2", Times.Monday(10), Times.Monday(12));
        return (await ApiClient.Json(second)).GetProperty("id").GetGuid();
    }

    private Task SuspendUser456Async() =>
        _factory.ChangeAsync(db =>
        {
            db.Suspensions.Add(Suspension.Create(_factory.User456, Times.Monday(0), Times.Local(2027, 1, 13, 0), "Myöhästely", _factory.Admin900, _factory.Clock.Now()).Value);
            return Task.CompletedTask;
        });
}
