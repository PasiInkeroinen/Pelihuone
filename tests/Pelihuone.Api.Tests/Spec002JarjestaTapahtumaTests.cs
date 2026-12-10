using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Bookings;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 002: Järjestä tapahtuma. Kriteerit 1–28 HTTP:llä SQLitea vasten, kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001:n lähtötila ja tiistaina 12.1.2027 varaukset 123 PC-4 12–14, 456 PC-5 13–15 ja 456 PS5 9–10.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec002JarjestaTapahtumaTests : IClassFixture<PelihuoneApiFactory>, IAsyncLifetime
{
    private readonly PelihuoneApiFactory _factory;
    private readonly ApiClient _api;
    private Guid _pc4By123;
    private Guid _pc5By456;
    private Guid _ps5By456;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec002JarjestaTapahtumaTests(PelihuoneApiFactory factory)
    {
        _factory = factory;
        _api = new ApiClient(factory.CreateRecordingClient());
    }

    private string T123 => _factory.Token123;

    private string T456 => _factory.Token456;

    private string T900 => _factory.Token900;

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _factory.ResetAsync();
        _pc4By123 = await BookAsync(T123, "PC-4", 12, 14);
        _pc5By456 = await BookAsync(T456, "PC-5", 13, 15);
        _ps5By456 = await BookAsync(T456, "PS5", 9, 10);
    }

    /// <inheritdoc />
    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Jarjesta_Admin_Luodaan()
    {
        // spec 002 kriteeri 1
        HttpResponseMessage response = await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));
        JsonElement roomEvent = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("Turnaus", roomEvent.GetProperty("nimi").GetString());
        Assert.Equal("2027-01-12T11:00:00Z", roomEvent.GetProperty("alku").GetString());
        Assert.Equal("2027-01-12T14:00:00Z", roomEvent.GetProperty("loppu").GetString());
        Assert.Equal("Admin 900", roomEvent.GetProperty("jarjestaja").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Jarjesta_VarauksetAjalla_PerutaanJaPalautetaan()
    {
        // spec 002 kriteeri 2
        JsonElement roomEvent = await ApiClient.Json(await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16)));
        Guid[] cancelled = roomEvent.GetProperty("perututVaraukset").EnumerateArray().Select(b => b.GetProperty("id").GetGuid()).ToArray();

        JsonElement pc4 = await ApiClient.Json(await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{_pc4By123}", T123));

        Assert.Equal([_pc4By123, _pc5By456], cancelled);
        Assert.Equal("peruttu", pc4.GetProperty("tila").GetString());
        Assert.Equal("tapahtuma", pc4.GetProperty("perumisenSyy").GetString());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Jarjesta_OsumatonVaraus_PysyyVoimassa()
    {
        // spec 002 kriteeri 3
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        JsonElement ps5 = await ApiClient.Json(await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{_ps5By456}", T456));

        Assert.Equal("voimassa", ps5.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task KaytettyAika_PerutunTunnit_PalautuvatKiintioon()
    {
        // spec 002 kriteeri 4
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        JsonElement used = await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/kaytetty-aika?paiva=2027-01-12", T456));

        Assert.Equal(60, used.GetProperty("kaytetty").GetInt32());
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Jarjesta_KokoAukiolopaiva_Luodaan()
    {
        // spec 002 kriteeri 5
        Assert.Equal(HttpStatusCode.Created, (await _api.Organize(T900, Times.Local(2027, 1, 13, 7), Times.Local(2027, 1, 13, 16))).StatusCode);
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Jarjesta_AlkaaKunVarausPaattyy_EiPeruta()
    {
        // spec 002 kriteeri 6
        HttpResponseMessage response = await _api.Organize(T900, Times.Tuesday(10), Times.Tuesday(12));
        JsonElement ps5 = await ApiClient.Json(await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{_ps5By456}", T456));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Empty((await ApiClient.Json(response)).GetProperty("perututVaraukset").EnumerateArray());
        Assert.Equal("voimassa", ps5.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Jarjesta_AlkuEiAikayksikonRajalla_HylkaaVirheellinenAikavali()
    {
        // spec 002 kriteeri 7
        await ApiClient.AssertError(await _api.Organize(T900, Times.Tuesday(13, 10), Times.Tuesday(16)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Jarjesta_SulkemisenYli_HylkaaSuljettu()
    {
        // spec 002 kriteeri 8
        await ApiClient.AssertError(await _api.Organize(T900, Times.Tuesday(15), Times.Tuesday(17)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Jarjesta_Lauantai_HylkaaSuljettu()
    {
        // spec 002 kriteeri 9
        await ApiClient.AssertError(await _api.Organize(T900, Times.Local(2027, 1, 16, 10), Times.Local(2027, 1, 16, 14)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Jarjesta_Menneisyyteen_HylkaaMenneisyydessa()
    {
        // spec 002 kriteeri 10
        await ApiClient.AssertError(await _api.Organize(T900, Times.Monday(7), Times.Monday(8)), HttpStatusCode.UnprocessableEntity, "menneisyydessa");
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Jarjesta_YliHorisontin_HylkaaLiianKaukana()
    {
        // spec 002 kriteeri 11
        await ApiClient.AssertError(await _api.Organize(T900, Times.Local(2027, 3, 16, 10), Times.Local(2027, 3, 16, 14)), HttpStatusCode.UnprocessableEntity, "liian-kaukana");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Jarjesta_PaallekkainenTapahtuma_HylkaaPaallekkainenTapahtuma()
    {
        // spec 002 kriteeri 12
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        await ApiClient.AssertError(await _api.Organize(T900, Times.Tuesday(15), Times.Tuesday(16)), HttpStatusCode.Conflict, "paallekkainen-tapahtuma");
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Jarjesta_PerakkainenTapahtuma_Luodaan()
    {
        // spec 002 kriteeri 13
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        Assert.Equal(HttpStatusCode.Created, (await _api.Organize(T900, Times.Tuesday(12), Times.Tuesday(13))).StatusCode);
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Jarjesta_AlkanutVarausAjalla_HylkaaEikaPeru()
    {
        // spec 002 kriteeri 14
        await _factory.MoveClockAsync(Times.Tuesday(12, 30));

        await ApiClient.AssertError(await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16)), HttpStatusCode.Conflict, "alkanut-varaus-tapahtuman-ajalla");

        Assert.Equal(0, await _factory.ReadAsync(db => db.RoomEvents.CountAsync()));
        Assert.Equal(3, await _factory.ReadAsync(db => db.Bookings.CountAsync(b => b.Status == BookingStatus.Active)));
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Jarjesta_TallennusEpaonnistuu_EiTapahtumaaEikaPerumisia()
    {
        // spec 002 kriteeri 15: tietokanta hylkää tapahtuman lisäyksen kesken yksikön.
        await _factory.ChangeAsync(db => db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER \"TestiTallennusEpaonnistuu\" BEFORE INSERT ON \"RoomEvents\" BEGIN SELECT RAISE(ABORT, 'testi'); END;"));

        HttpResponseMessage response = await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        Assert.NotEqual(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(0, await _factory.ReadAsync(db => db.RoomEvents.CountAsync()));
        Assert.Equal(3, await _factory.ReadAsync(db => db.Bookings.CountAsync(b => b.Status == BookingStatus.Active)));
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Varaa_TapahtumanAikana_HylkaaTapahtumaKaynnissa()
    {
        // spec 002 kriteeri 16
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        await ApiClient.AssertError(await _api.Book(T123, "PC-1", Times.Tuesday(15), Times.Tuesday(15, 30)), HttpStatusCode.Conflict, "tapahtuma-kaynnissa");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Varaa_EnnenTapahtumaa_Luodaan()
    {
        // spec 002 kriteeri 17
        await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16));

        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-1", Times.Tuesday(12), Times.Tuesday(13))).StatusCode);
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Jarjesta_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 002 kriteeri 18
        await ApiClient.AssertError(await _api.Organize(T123, Times.Tuesday(13), Times.Tuesday(16)), HttpStatusCode.Forbidden, "ei-oikeutta");

        Assert.Equal(3, await _factory.ReadAsync(db => db.Bookings.CountAsync(b => b.Status == BookingStatus.Active)));
    }

    /// <summary>Kriteeri 19.</summary>
    [Fact]
    [Criterion(19)]
    public async Task Jarjesta_IlmanIstuntoa_HylkaaKirjautuminenPuuttuu()
    {
        // spec 002 kriteeri 19
        await ApiClient.AssertError(await _api.Organize(null, Times.Tuesday(13), Times.Tuesday(16)), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 20.</summary>
    [Fact]
    [Criterion(20)]
    public async Task Jarjesta_NimiPuuttuu_HylkaaVirheellinenPyynto()
    {
        // spec 002 kriteeri 20
        HttpResponseMessage response = await _api.SendRaw(HttpMethod.Post, "/api/v1/tapahtumat", T900, """{ "alku": "2027-01-12T13:00:00+02:00", "loppu": "2027-01-12T16:00:00+02:00" }""");

        await ApiClient.AssertError(response, HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 21.</summary>
    [Fact]
    [Criterion(21)]
    public async Task Peru_EnnenAlkua_AikaVapautuu()
    {
        // spec 002 kriteeri 21
        Guid id = await OrganizeAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await _api.Send(HttpMethod.Delete, $"/api/v1/tapahtumat/{id}", T900)).StatusCode);
        Assert.Equal(0, (await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/tapahtumat?alkaen=2027-01-11", null))).GetProperty("yhteensa").GetInt32());
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(T123, "PC-4", Times.Tuesday(13), Times.Tuesday(14))).StatusCode);
    }

    /// <summary>Kriteeri 22.</summary>
    [Fact]
    [Criterion(22)]
    public async Task Peru_Tapahtuma_PerututVarauksetEivatPalaa()
    {
        // spec 002 kriteeri 22
        Guid id = await OrganizeAsync();
        await _api.Send(HttpMethod.Delete, $"/api/v1/tapahtumat/{id}", T900);

        JsonElement pc5 = await ApiClient.Json(await _api.Send(HttpMethod.Get, $"/api/v1/varaukset/{_pc5By456}", T456));

        Assert.Equal("peruttu", pc5.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 23.</summary>
    [Fact]
    [Criterion(23)]
    public async Task Peru_Alkanut_HylkaaJoAlkanut()
    {
        // spec 002 kriteeri 23
        Guid id = await OrganizeAsync();
        await _factory.MoveClockAsync(Times.Tuesday(13, 30));

        await ApiClient.AssertError(await _api.Send(HttpMethod.Delete, $"/api/v1/tapahtumat/{id}", T900), HttpStatusCode.Conflict, "jo-alkanut");
    }

    /// <summary>Kriteeri 24.</summary>
    [Fact]
    [Criterion(24)]
    public async Task Peru_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 002 kriteeri 24
        Guid id = await OrganizeAsync();

        await ApiClient.AssertError(await _api.Send(HttpMethod.Delete, $"/api/v1/tapahtumat/{id}", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 25.</summary>
    [Fact]
    [Criterion(25)]
    public async Task Listaa_Vierailija_NimiJaAikaIlmanPerutuja()
    {
        // spec 002 kriteeri 25
        await OrganizeAsync();

        HttpResponseMessage response = await _api.Send(HttpMethod.Get, "/api/v1/tapahtumat?alkaen=2027-01-11", null);
        JsonElement first = (await ApiClient.Json(response)).GetProperty("kohteet")[0];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Turnaus", first.GetProperty("nimi").GetString());
        Assert.Equal("2027-01-12T11:00:00Z", first.GetProperty("alku").GetString());
        Assert.False(first.TryGetProperty("perututVaraukset", out _));
        Assert.False(first.TryGetProperty("jarjestaja", out _));
    }

    /// <summary>Kriteeri 26.</summary>
    [Fact]
    [Criterion(26)]
    public async Task SaatavuusNyt_TapahtumaKaynnissa_KaikkiVarattu()
    {
        // spec 002 kriteeri 26
        await OrganizeAsync();
        await _factory.MoveClockAsync(Times.Tuesday(14));

        JsonElement[] stations = (await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/saatavuus/nyt", null))).EnumerateArray().ToArray();

        Assert.Equal(8, stations.Length);
        Assert.All(stations, s =>
        {
            Assert.False(s.GetProperty("vapaa").GetBoolean());
            Assert.Equal("Turnaus", s.GetProperty("tapahtuma").GetString());
            Assert.Equal("2027-01-12T14:00:00Z", s.GetProperty("varattuAsti").GetString());
        });
    }

    /// <summary>Kriteeri 27.</summary>
    [Fact]
    [Criterion(27)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 002 kriteeri 27
        JsonElement roomEvent = await ApiClient.Json(await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16)));
        await _api.Send(HttpMethod.Get, "/api/v1/tapahtumat?alkaen=2027-01-11", T123);
        await _api.Send(HttpMethod.Get, "/api/v1/saatavuus?paiva=2027-01-12", T456);

        Assert.All(roomEvent.GetProperty("perututVaraukset").EnumerateArray(), b => Assert.Equal(JsonValueKind.String, b.GetProperty("varaaja").ValueKind));
        Assert.All(roomEvent.GetProperty("perututVaraukset").EnumerateArray(), b => Assert.True(Guid.TryParse(b.GetProperty("varaaja").GetString(), out _)));
        Assert.All(_factory.ResponseBodies, Privacy.AssertClean);
    }

    /// <summary>Kriteeri 28.</summary>
    [Fact]
    [Criterion(28)]
    public async Task Lue_Toiminnot_PeruVainAdminilleEnnenAlkua()
    {
        // spec 002 kriteeri 28
        JsonElement organized = await ApiClient.Json(await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16)));
        Guid id = organized.GetProperty("id").GetGuid();

        Assert.Equal(["peru"], Actions(organized));
        Assert.Equal(["peru"], await EventActionsAsync(T900, id));
        Assert.Empty(await EventActionsAsync(T123, id));
        Assert.Empty(await EventActionsAsync(null, id));

        await _factory.MoveClockAsync(Times.Tuesday(13, 30));
        Assert.Empty(await EventActionsAsync(T900, id));
    }

    private static string[] Actions(JsonElement item) =>
        item.GetProperty("toiminnot").EnumerateArray().Select(a => a.GetString()!).ToArray();

    private async Task<string[]> EventActionsAsync(string? token, Guid id)
    {
        HttpResponseMessage response = await _api.Send(HttpMethod.Get, $"/api/v1/tapahtumat/{id}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Actions(await ApiClient.Json(response));
    }

    private async Task<Guid> BookAsync(string token, string station, int startHour, int endHour)
    {
        HttpResponseMessage response = await _api.Book(token, station, Times.Tuesday(startHour), Times.Tuesday(endHour));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("id").GetGuid();
    }

    private async Task<Guid> OrganizeAsync() =>
        (await ApiClient.Json(await _api.Organize(T900, Times.Tuesday(13), Times.Tuesday(16)))).GetProperty("id").GetGuid();
}
