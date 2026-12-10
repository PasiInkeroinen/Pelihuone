using Pelihuone.Domain.Users;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 004: Peru, siirrä ja pidennä varaus. Kriteerit 1–21 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001 ja käyttäjän 123 varaus V = PC-4 ma 10.00–11.00.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec004PeruSiirraPidennaTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    private Guid _v;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec004PeruSiirraPidennaTests(PelihuoneApiFactory factory)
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
    public async Task Siirra_UuteenAikaan_Onnistuu()
    {
        // spec 004 kriteeri 1
        JsonElement moved = await OkAsync(await Patch(T123, new { alku = Times.Iso(Times.Monday(12)), loppu = Times.Iso(Times.Monday(13)) }));

        Assert.Equal(Times.Utc(Times.Monday(12)), moved.GetProperty("alku").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Siirra_ToiseenPisteeseen_SamaAika()
    {
        // spec 004 kriteeri 2
        JsonElement moved = await OkAsync(await Patch(T123, new { pelipiste = "PC-5" }));

        Assert.Equal("PC-5", moved.GetProperty("pelipiste").GetString());
        Assert.Equal(Times.Utc(Times.Monday(10)), moved.GetProperty("alku").GetString());
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Siirra_ToisenVarauksenPaalle_HylkaaPaallekkainenVaraus()
    {
        // spec 004 kriteeri 3
        await BookIdAsync(T456, "PC-4", Times.Monday(12), Times.Monday(13));

        await ApiClient.AssertError(await Patch(T123, Slot(12, 30, 13, 30)), HttpStatusCode.Conflict, "paallekkainen-varaus");
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Siirra_OmanVanhanValinPaalle_Onnistuu()
    {
        // spec 004 kriteeri 4
        Assert.Equal(HttpStatusCode.OK, (await Patch(T123, Slot(10, 30, 11, 30))).StatusCode);
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Siirra_SuljettuunAikaan_HylkaaSuljettu()
    {
        // spec 004 kriteeri 5
        await ApiClient.AssertError(await Patch(T123, Slot(15, 30, 16, 30)), HttpStatusCode.UnprocessableEntity, "suljettu");
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Siirra_TapahtumanAjalle_HylkaaTapahtumaKaynnissa()
    {
        // spec 004 kriteeri 6
        await Api.Organize(T900, Times.Monday(13), Times.Monday(16));

        await ApiClient.AssertError(await Patch(T123, Slot(13, 0, 14, 0)), HttpStatusCode.Conflict, "tapahtuma-kaynnissa");
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Siirra_Alkanut_HylkaaJoAlkanut()
    {
        // spec 004 kriteeri 7
        Factory.Clock.Set(Times.Monday(10, 15));

        await ApiClient.AssertError(await Patch(T123, Slot(12, 0, 13, 0)), HttpStatusCode.Conflict, "jo-alkanut");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Pidenna_EnnenAlkua_Onnistuu()
    {
        // spec 004 kriteeri 8
        JsonElement extended = await OkAsync(await Patch(T123, new { loppu = Times.Iso(Times.Monday(12)) }));

        Assert.Equal(Times.Utc(Times.Monday(12)), extended.GetProperty("loppu").GetString());
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Pidenna_YliEnimmaiskeston_HylkaaLiianPitka()
    {
        // spec 004 kriteeri 9
        await ApiClient.AssertError(await Patch(T123, new { loppu = Times.Iso(Times.Monday(14, 15)) }), HttpStatusCode.UnprocessableEntity, "liian-pitka");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Pidenna_YliKiintion_HylkaaPaivakiintioTaynna()
    {
        // spec 004 kriteeri 10
        await BookIdAsync(T123, "PC-1", Times.Monday(12), Times.Monday(15));

        await ApiClient.AssertError(await Patch(T123, new { loppu = Times.Iso(Times.Monday(12)) }), HttpStatusCode.Conflict, "paivakiintio-taynna");
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Pidenna_Alkanut_HylkaaJoAlkanut()
    {
        // spec 004 kriteeri 11
        Factory.Clock.Set(Times.Monday(10, 15));

        await ApiClient.AssertError(await Patch(T123, new { loppu = Times.Iso(Times.Monday(12)) }), HttpStatusCode.Conflict, "jo-alkanut");
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Siirra_ToisenOpiskelijanVaraus_HylkaaEiOikeutta()
    {
        // spec 004 kriteeri 12
        await ApiClient.AssertError(await Patch(T456, Slot(12, 0, 13, 0)), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Siirra_Admin_Onnistuu()
    {
        // spec 004 kriteeri 13
        Assert.Equal(HttpStatusCode.OK, (await Patch(T900, Slot(12, 0, 13, 0))).StatusCode);
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Peru_Oma_SyyVaraaja()
    {
        // spec 004 kriteeri 14
        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{_v}", T123)).StatusCode);

        JsonElement booking = await GetBookingAsync(T123, _v);
        Assert.Equal("peruttu", booking.GetProperty("tila").GetString());
        Assert.Equal("varaaja", booking.GetProperty("perumisenSyy").GetString());
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Peru_Admin_SyyAdmin()
    {
        // spec 004 kriteeri 15
        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{_v}", T900)).StatusCode);

        Assert.Equal("admin", (await GetBookingAsync(T123, _v)).GetProperty("perumisenSyy").GetString());
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Peru_AlkanutAdmin_HylkaaJoAlkanut()
    {
        // spec 004 kriteeri 16
        Factory.Clock.Set(Times.Monday(10, 15));

        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{_v}", T900), HttpStatusCode.Conflict, "jo-alkanut");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task OmatVaraukset_VainOmatTulevatJarjestyksessa()
    {
        // spec 004 kriteeri 17
        Guid tuesday = await BookIdAsync(T123, "PC-1", Times.Tuesday(10), Times.Tuesday(11));
        Guid cancelled = await BookIdAsync(T123, "PC-2", Times.Monday(12), Times.Monday(13));
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{cancelled}", T123);
        await BookIdAsync(T456, "PC-3", Times.Monday(12), Times.Monday(13));

        JsonElement page = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/varaukset/omat", T123));

        Assert.Equal([_v, tuesday], page.GetProperty("kohteet").EnumerateArray().Select(b => b.GetProperty("id").GetGuid()));
        Assert.Equal(2, page.GetProperty("yhteensa").GetInt32());
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Paivita_EiKenttia_HylkaaVirheellinenPyynto()
    {
        // spec 004 kriteeri 18
        await ApiClient.AssertError(await Api.SendRaw(HttpMethod.Patch, $"/api/v1/varaukset/{_v}", T123, "{}"), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 19.</summary>
    [Fact]
    [Criterion(19)]
    public async Task Siirra_Estetty_HylkaaKayttajaEstetty()
    {
        // spec 004 kriteeri 19
        await Factory.ChangeAsync(db =>
        {
            db.Suspensions.Add(Suspension.Create(Factory.User123, Times.Monday(9), Times.Monday(15), null, Factory.Admin900, Factory.Clock.Now()).Value);
            return Task.CompletedTask;
        });

        await ApiClient.AssertError(await Patch(T123, Slot(12, 0, 13, 0)), HttpStatusCode.Forbidden, "kayttaja-estetty");
    }

    /// <summary>Kriteeri 20.</summary>
    [Fact]
    [Criterion(20)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 004 kriteeri 20
        await Patch(T123, Slot(12, 0, 13, 0));
        await Api.Send(HttpMethod.Get, "/api/v1/varaukset/omat", T123);

        AssertAllResponsesClean();
    }

    /// <summary>Kriteeri 21.</summary>
    [Fact]
    [Criterion(21)]
    public async Task Lue_Toiminnot_MuutoksetVainEnnenAlkua()
    {
        // spec 004 kriteeri 21
        string[] change = ["peru", "siirra", "pidenna"];
        Assert.Equal(change, await ActionsAsync(T123));
        Assert.Equal(change, await ActionsAsync(T900));

        Factory.Clock.Set(Times.Monday(10, 15));
        Assert.Empty((await ActionsAsync(T123)).Intersect(change));

        Factory.Clock.Set(Times.Monday(8));
        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{_v}", T123)).StatusCode);
        Assert.Empty(await ActionsAsync(T123));
    }

    private static object Slot(int startHour, int startMinute, int endHour, int endMinute) =>
        new { alku = Times.Iso(Times.Monday(startHour, startMinute)), loppu = Times.Iso(Times.Monday(endHour, endMinute)) };

    private static async Task<JsonElement> OkAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ApiClient.Json(response);
    }

    private async Task<string[]> ActionsAsync(string token) =>
        (await GetBookingAsync(token, _v)).GetProperty("toiminnot").EnumerateArray().Select(a => a.GetString()!).ToArray();

    private Task<HttpResponseMessage> Patch(string token, object body) =>
        Api.Send(HttpMethod.Patch, $"/api/v1/varaukset/{_v}", token, body);
}
