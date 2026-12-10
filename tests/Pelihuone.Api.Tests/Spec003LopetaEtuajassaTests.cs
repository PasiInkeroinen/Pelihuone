using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 003: Lopeta varaus etuajassa. Kriteerit 1–12 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001 ja käyttäjän 123 varaus V = PC-4 ma 10.00–11.00.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec003LopetaEtuajassaTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    private Guid _v;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec003LopetaEtuajassaTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <inheritdoc />
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _v = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Lopeta_Kaynnissa_LoppuSeuraavalleRajalle()
    {
        // spec 003 kriteeri 1
        Factory.Clock.Set(Times.Monday(10, 20));

        HttpResponseMessage response = await End(T123);
        JsonElement booking = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("2027-01-11T08:30:00Z", booking.GetProperty("loppu").GetString());
        Assert.Equal("2027-01-11T08:20:00Z", booking.GetProperty("lopetettu").GetString());
        Assert.Equal("voimassa", booking.GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Lopeta_SaatavuusNyt_PisteVapautuuRajalla()
    {
        // spec 003 kriteeri 2
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);

        JsonElement busy = Pc4(await NowAsync());
        Factory.Clock.Set(Times.Monday(10, 30));
        JsonElement free = Pc4(await NowAsync());

        Assert.Equal("2027-01-11T08:30:00Z", busy.GetProperty("varattuAsti").GetString());
        Assert.True(free.GetProperty("vapaa").GetBoolean());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Lopeta_ToinenVaraaHetiPerään_Onnistuu()
    {
        // spec 003 kriteeri 3
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);

        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T456, "PC-4", Times.Monday(10, 30), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Lopeta_Kiintio_KuluttaaAlustaLopetukseen()
    {
        // spec 003 kriteeri 4
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);

        JsonElement used = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/kaytetty-aika?paiva=2027-01-11", T123));

        Assert.Equal(30, used.GetProperty("kaytetty").GetInt32());
        Assert.Equal(210, used.GetProperty("jaljella").GetInt32());
        Assert.Equal(HttpStatusCode.Created, (await Api.Book(T123, "PC-5", Times.Monday(12), Times.Monday(15, 30))).StatusCode);
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Lopeta_AikayksikonRajalla_LoppuLopetushetki()
    {
        // spec 003 kriteeri 5
        Factory.Clock.Set(Times.Monday(10, 30));

        Assert.Equal("2027-01-11T08:30:00Z", (await ApiClient.Json(await End(T123))).GetProperty("loppu").GetString());
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Lopeta_EiKaynnissaTaiPeruttu_Hylataan()
    {
        // spec 003 kriteeri 6
        Factory.Clock.Set(Times.Monday(9, 55));
        await ApiClient.AssertError(await End(T123), HttpStatusCode.Conflict, "ei-kaynnissa");

        Factory.Clock.Set(Times.Monday(11, 5));
        await ApiClient.AssertError(await End(T123), HttpStatusCode.Conflict, "ei-kaynnissa");

        Factory.Clock.Set(Times.Monday(8));
        Guid cancelled = await BookIdAsync(T123, "PC-5", Times.Monday(12), Times.Monday(13));
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{cancelled}", T123);
        Factory.Clock.Set(Times.Monday(12, 10));
        await ApiClient.AssertError(await Api.Send(HttpMethod.Post, $"/api/v1/varaukset/{cancelled}/lopetus", T123), HttpStatusCode.Conflict, "jo-peruttu");
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Lopeta_ToisenVaraus_VainAdmin()
    {
        // spec 003 kriteeri 7
        Factory.Clock.Set(Times.Monday(10, 20));

        await ApiClient.AssertError(await End(T456), HttpStatusCode.Forbidden, "ei-oikeutta");
        Assert.Equal(HttpStatusCode.OK, (await End(T900)).StatusCode);
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Lopeta_JalkeenOmissa_EiNayPaattynyt()
    {
        // spec 003 kriteeri 8
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);
        Factory.Clock.Set(Times.Monday(10, 31));

        JsonElement own = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/varaukset/omat", T123));

        Assert.DoesNotContain(own.GetProperty("kohteet").EnumerateArray(), b => b.GetProperty("id").GetGuid() == _v);
        Assert.Equal("paattynyt", (await GetBookingAsync(T123, _v)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task CheckIn_EiOle_VarausPysyyVoimassa()
    {
        // spec 003 kriteeri 9
        Assert.Equal(HttpStatusCode.NotFound, (await Api.Send(HttpMethod.Post, $"/api/v1/varaukset/{_v}/check-in", T123)).StatusCode);

        JsonElement policy = (await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/asetukset", null))).GetProperty("varausasetukset");
        Assert.False(policy.TryGetProperty("armoaika", out _));

        HttpResponseMessage set = await Api.Send(HttpMethod.Put, "/api/v1/asetukset/varausasetukset", T900, new
        {
            aikayksikko = 15,
            vahimmaiskesto = 30,
            enimmaiskesto = 240,
            paivakiintio = 240,
            varaushorisonttiPaivina = 60,
        });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);

        Factory.Clock.Set(Times.Monday(10, 16));
        Assert.Equal("voimassa", (await GetBookingAsync(T123, _v)).GetProperty("tila").GetString());
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 003 kriteeri 10
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);
        await GetBookingAsync(T123, _v);
        await NowAsync();

        AssertAllResponsesClean();
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Lue_Toiminnot_LopetaVainKaynnissa()
    {
        // spec 003 kriteeri 11
        Factory.Clock.Set(Times.Monday(9, 55));
        Assert.DoesNotContain("lopeta", await ActionsAsync(T123));

        Factory.Clock.Set(Times.Monday(10, 20));
        Assert.Equal(["lopeta"], await ActionsAsync(T123));
        Assert.Equal(["lopeta"], await ActionsAsync(T900));

        Factory.Clock.Set(Times.Monday(11, 5));
        Assert.Empty(await ActionsAsync(T123));
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Lopeta_JoLopetettu_HylkaaJaEiToimintoja()
    {
        // spec 003 kriteeri 12
        Factory.Clock.Set(Times.Monday(10, 20));
        await End(T123);
        Factory.Clock.Set(Times.Monday(10, 25));

        Assert.Empty(await ActionsAsync(T123));
        Assert.Empty(await ActionsAsync(T900));
        await ApiClient.AssertError(await End(T123), HttpStatusCode.Conflict, "jo-lopetettu");
        await ApiClient.AssertError(await End(T900), HttpStatusCode.Conflict, "jo-lopetettu");

        JsonElement booking = await GetBookingAsync(T123, _v);
        Assert.Equal("2027-01-11T08:30:00Z", booking.GetProperty("loppu").GetString());
        Assert.Equal("2027-01-11T08:20:00Z", booking.GetProperty("lopetettu").GetString());
    }

    private static JsonElement Pc4(JsonElement[] stations) =>
        stations.Single(s => s.GetProperty("pelipiste").GetString() == "PC-4");

    private async Task<string[]> ActionsAsync(string token) =>
        (await GetBookingAsync(token, _v)).GetProperty("toiminnot").EnumerateArray().Select(a => a.GetString()!).ToArray();

    private Task<HttpResponseMessage> End(string token) =>
        Api.Send(HttpMethod.Post, $"/api/v1/varaukset/{_v}/lopetus", token);

    private async Task<JsonElement[]> NowAsync() =>
        (await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/saatavuus/nyt", null))).EnumerateArray().ToArray();
}
