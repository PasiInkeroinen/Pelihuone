using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 008: Aukioloajat, varausasetukset, roolit ja estot. Kriteerit 1–23 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec008AsetuksetTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec008AsetuksetTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Asetukset_Vierailija_AukioloPoikkeuksetJaVarausasetukset()
    {
        // spec 008 kriteeri 1
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, "/api/v1/asetukset", null);
        JsonElement settings = await ApiClient.Json(response);
        JsonElement hours = settings.GetProperty("aukioloajat");
        JsonElement policy = settings.GetProperty("varausasetukset");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["maanantai", "tiistai", "keskiviikko", "torstai", "perjantai"], hours.EnumerateObject().Select(d => d.Name));
        Assert.Equal("07:00", hours.GetProperty("maanantai").GetProperty("aukeaa").GetString());
        Assert.Equal("16:00", hours.GetProperty("maanantai").GetProperty("sulkeutuu").GetString());
        Assert.Equal("2027-01-15", settings.GetProperty("poikkeuspaivat")[0].GetProperty("paiva").GetString());
        Assert.Equal(15, policy.GetProperty("aikayksikko").GetInt32());
        Assert.Equal(30, policy.GetProperty("vahimmaiskesto").GetInt32());
        Assert.Equal(240, policy.GetProperty("enimmaiskesto").GetInt32());
        Assert.Equal(240, policy.GetProperty("paivakiintio").GetInt32());
        Assert.Equal(60, policy.GetProperty("varaushorisonttiPaivina").GetInt32());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Aukioloajat_LauantaiLisatty_LauantaiVarattavissa()
    {
        // spec 008 kriteeri 2
        Dictionary<string, object> hours = Weekdays();
        hours["lauantai"] = new { aukeaa = "10:00", sulkeutuu = "14:00" };

        HttpResponseMessage response = await Api.Send(HttpMethod.Put, "/api/v1/asetukset/aukioloajat", T900, hours);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("10:00", (await ApiClient.Json(response)).GetProperty("aukioloajat").GetProperty("lauantai").GetProperty("aukeaa").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-4", Times.Local(2027, 1, 16, 10), Times.Local(2027, 1, 16, 11))).StatusCode);
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Aukioloajat_AvausSulkemisenJalkeen_HylkaaVirheellisetAsetukset()
    {
        // spec 008 kriteeri 3
        Dictionary<string, object> hours = Weekdays();
        hours["maanantai"] = new { aukeaa = "16:00", sulkeutuu = "07:00" };

        JsonElement error = await ApiClient.AssertError(await Api.Send(HttpMethod.Put, "/api/v1/asetukset/aukioloajat", T900, hours), HttpStatusCode.UnprocessableEntity, "virheelliset-asetukset");

        Assert.Equal("maanantai", error.GetProperty("tiedot").GetProperty("viikonpaiva").GetString());
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Poikkeuspaiva_Suljettu_VarausHylataan()
    {
        // spec 008 kriteeri 4
        Assert.Equal(HttpStatusCode.OK, (await SetException("2027-01-13", new { })).StatusCode);

        await ApiClient.AssertError(await Api.Book(T123, "PC-4", Times.Local(2027, 1, 13, 10), Times.Local(2027, 1, 13, 11)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Poikkeuspaiva_LyhennettyAika_VainAukioloAikanaVarattavissa()
    {
        // spec 008 kriteeri 5
        Assert.Equal(HttpStatusCode.OK, (await SetException("2027-01-14", new { aukeaa = "09:00", sulkeutuu = "12:00" })).StatusCode);

        await ApiClient.AssertError(await Api.Book(T123, "PC-4", Times.Local(2027, 1, 14, 12), Times.Local(2027, 1, 14, 13)), HttpStatusCode.UnprocessableEntity, "suljettu");
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-4", Times.Local(2027, 1, 14, 9), Times.Local(2027, 1, 14, 10))).StatusCode);
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Poikkeuspaiva_Poistettu_PaivaVarattavissa()
    {
        // spec 008 kriteeri 6
        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, "/api/v1/asetukset/poikkeuspaivat/2027-01-15", T900)).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-4", Times.Local(2027, 1, 15, 10), Times.Local(2027, 1, 15, 11))).StatusCode);
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Poikkeuspaiva_VanhaVaraus_PysyyVoimassa()
    {
        // spec 008 kriteeri 7
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Local(2027, 1, 13, 10), Times.Local(2027, 1, 13, 11));

        await SetException("2027-01-13", new { });

        Assert.Equal("voimassa", (await GetBookingAsync(T123, booking)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Varausasetukset_Aikayksikko30_VarttiHylataan()
    {
        // spec 008 kriteeri 8
        HttpResponseMessage response = await SetPolicy(T900, timeUnit: 30);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(30, (await ApiClient.Json(response)).GetProperty("varausasetukset").GetProperty("aikayksikko").GetInt32());
        await ApiClient.AssertError(await Api.Book(T123, "PC-4", Times.Monday(10, 15), Times.Monday(11, 15)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Varausasetukset_EnimmaiskestoYliKiintion_HylkaaVirheellisetAsetukset()
    {
        // spec 008 kriteeri 9
        await ApiClient.AssertError(await SetPolicy(T900, maximum: 300, quota: 240), HttpStatusCode.UnprocessableEntity, "virheelliset-asetukset");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Varausasetukset_EnimmaiskestoLyhenee_VanhaVarausEnnallaan()
    {
        // spec 008 kriteeri 10
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(13));

        Assert.Equal(HttpStatusCode.OK, (await SetPolicy(T900, maximum: 120)).StatusCode);

        JsonElement old = await GetBookingAsync(T123, booking);
        Assert.Equal(Times.Utc(Times.Monday(10)), old.GetProperty("alku").GetString());
        Assert.Equal(Times.Utc(Times.Monday(13)), old.GetProperty("loppu").GetString());
        Assert.Equal("voimassa", old.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Asetukset_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 008 kriteeri 11
        await ApiClient.AssertError(await Api.Send(HttpMethod.Put, "/api/v1/asetukset/aukioloajat", T123, Weekdays()), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await SetException("2027-01-13", new { }, T123), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, "/api/v1/asetukset/poikkeuspaivat/2027-01-15", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await SetPolicy(T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Rooli_Admin_VoiJarjestaaTapahtuman()
    {
        // spec 008 kriteeri 12
        HttpResponseMessage response = await AssignRole(T900, Factory.User456, "admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("admin", (await ApiClient.Json(response)).GetProperty("rooli").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Api.Organize(T456, Times.Tuesday(13), Times.Tuesday(16))).StatusCode);
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Rooli_Vierailija_HylkaaVirheellinenArvo()
    {
        // spec 008 kriteeri 13
        await ApiClient.AssertError(await AssignRole(T900, Factory.User456, "vierailija"), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Rooli_TuntematonKayttaja_HylkaaEiLoydy()
    {
        // spec 008 kriteeri 14
        await ApiClient.AssertError(await AssignRole(T900, Guid.NewGuid(), "admin"), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Rooli_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 008 kriteeri 15
        await ApiClient.AssertError(await AssignRole(T123, Factory.User123, "admin"), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Esto_Asetettu_EstettyEiVaraa()
    {
        // spec 008 kriteeri 16
        HttpResponseMessage response = await Suspend(T900, Factory.User456, Times.Monday(8), Times.Local(2027, 1, 13, 0));
        JsonElement suspension = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Factory.User456, suspension.GetProperty("kayttaja").GetGuid());
        Assert.Equal("Sääntörikkomus", suspension.GetProperty("syy").GetString());
        await ApiClient.AssertError(await Api.Book(T456, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.Forbidden, "kayttaja-estetty");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Esto_PeruuEstonAjalleOsuvanVarauksen_MuutPysyvat()
    {
        // spec 008 kriteeri 17
        Guid tuesday = await BookIdAsync(T456, "PC-4", Times.Tuesday(10), Times.Tuesday(11));
        Guid wednesday = await BookIdAsync(T456, "PC-4", Times.Local(2027, 1, 13, 10), Times.Local(2027, 1, 13, 11));

        JsonElement suspension = await ApiClient.Json(await Suspend(T900, Factory.User456, Times.Tuesday(0), Times.Local(2027, 1, 13, 0)));
        JsonElement cancelled = Assert.Single(suspension.GetProperty("perututVaraukset").EnumerateArray());

        Assert.Equal(tuesday, cancelled.GetProperty("id").GetGuid());
        JsonElement tuesdayBooking = await GetBookingAsync(T456, tuesday);
        Assert.Equal("peruttu", tuesdayBooking.GetProperty("tila").GetString());
        Assert.Equal("esto", tuesdayBooking.GetProperty("perumisenSyy").GetString());
        Assert.Equal("voimassa", (await GetBookingAsync(T456, wednesday)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Esto_AlkanutVaraus_PysyyVoimassa()
    {
        // spec 008 kriteeri 18
        Guid started = await BookIdAsync(T456, "PC-4", Times.Monday(10), Times.Monday(11));
        Factory.Clock.Set(Times.Monday(10, 15));

        JsonElement suspension = await ApiClient.Json(await Suspend(T900, Factory.User456, Times.Monday(10, 15), Times.Tuesday(0)));

        Assert.Empty(suspension.GetProperty("perututVaraukset").EnumerateArray());
        Assert.Equal("voimassa", (await GetBookingAsync(T456, started)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 19.</summary>
    [Fact]
    [Criterion(19)]
    public async Task Esto_Poistettu_VoiTaasVarata()
    {
        // spec 008 kriteeri 19
        Guid suspension = (await ApiClient.Json(await Suspend(T900, Factory.User456, Times.Monday(8), Times.Local(2027, 1, 13, 0)))).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/estot/{suspension}", T900)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T456, "PC-4", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 20.</summary>
    [Fact]
    [Criterion(20)]
    public async Task Esto_LoppuMenneisyydessa_HylkaaVirheellinenAikavali()
    {
        // spec 008 kriteeri 20
        await ApiClient.AssertError(await Suspend(T900, Factory.User456, Times.Monday(6), Times.Monday(7)), HttpStatusCode.UnprocessableEntity, "virheellinen-aikavali");
    }

    /// <summary>Kriteeri 21.</summary>
    [Fact]
    [Criterion(21)]
    public async Task Esto_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 008 kriteeri 21
        await ApiClient.AssertError(await Suspend(T123, Factory.User456, Times.Monday(8), Times.Tuesday(0)), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 22.</summary>
    [Fact]
    [Criterion(22)]
    public async Task Asetustesti_SamaPyynto_AsetuksetRatkaisevat()
    {
        // spec 008 kriteeri 22: asetukset luetaan ajossa, ei koodista (kielto 9).
        Assert.Equal(HttpStatusCode.OK, (await SetPolicy(T900, maximum: 240)).StatusCode);
        Guid underA = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(13));
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{underA}", T123);

        Assert.Equal(HttpStatusCode.OK, (await SetPolicy(T900, maximum: 120)).StatusCode);

        await ApiClient.AssertError(await Api.Book(T123, "PC-4", Times.Monday(10), Times.Monday(13)), HttpStatusCode.UnprocessableEntity, "liian-pitka");
    }

    /// <summary>Kriteeri 23.</summary>
    [Fact]
    [Criterion(23)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 008 kriteeri 23
        await Api.Send(HttpMethod.Get, "/api/v1/asetukset", null);
        await Api.Send(HttpMethod.Put, "/api/v1/asetukset/aukioloajat", T900, Weekdays());
        await SetException("2027-01-13", new { aukeaa = "09:00", sulkeutuu = "12:00" });
        await SetPolicy(T900);
        await AssignRole(T900, Factory.User456, "admin");
        await BookIdAsync(T123, "PC-4", Times.Tuesday(10), Times.Tuesday(11));
        await Suspend(T900, Factory.User123, Times.Monday(8), Times.Local(2027, 1, 13, 0));

        AssertAllResponsesClean();
    }

    private static Dictionary<string, object> Weekdays() => new()
    {
        ["maanantai"] = new { aukeaa = "07:00", sulkeutuu = "16:00" },
        ["tiistai"] = new { aukeaa = "07:00", sulkeutuu = "16:00" },
        ["keskiviikko"] = new { aukeaa = "07:00", sulkeutuu = "16:00" },
        ["torstai"] = new { aukeaa = "07:00", sulkeutuu = "16:00" },
        ["perjantai"] = new { aukeaa = "07:00", sulkeutuu = "16:00" },
    };

    private Task<HttpResponseMessage> SetException(string day, object times, string? token = null) =>
        Api.Send(HttpMethod.Put, $"/api/v1/asetukset/poikkeuspaivat/{day}", token ?? T900, times);

    private Task<HttpResponseMessage> SetPolicy(string token, int timeUnit = 15, int maximum = 240, int quota = 240) =>
        Api.Send(HttpMethod.Put, "/api/v1/asetukset/varausasetukset", token, new
        {
            aikayksikko = timeUnit,
            vahimmaiskesto = 30,
            enimmaiskesto = maximum,
            paivakiintio = quota,
            varaushorisonttiPaivina = 60,
            armoaika = 15,
        });

    private Task<HttpResponseMessage> AssignRole(string token, Guid userId, string role) =>
        Api.Send(HttpMethod.Put, $"/api/v1/kayttajat/{userId}/rooli", token, new { rooli = role });

    private Task<HttpResponseMessage> Suspend(string token, Guid userId, DateTimeOffset start, DateTimeOffset end) =>
        Api.Send(HttpMethod.Post, "/api/v1/estot", token, new { kayttaja = userId, alku = Times.Iso(start), loppu = Times.Iso(end), syy = "Sääntörikkomus" });
}
