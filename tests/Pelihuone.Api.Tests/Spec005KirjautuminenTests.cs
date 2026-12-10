using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Users;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 005: Kirjautuminen ja oma tili. Kriteerit 1–41 HTTP:llä SQLitea vasten, kriteerinumeron järjestyksessä.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec005KirjautuminenTests : IClassFixture<PelihuoneApiFactory>, IAsyncLifetime
{
    private const string NewAddress = "uusi@edu.xamk.fi";

    // Osoitteet, joita tämä spec käyttää; yksikään ei saa näkyä lokissa (kriteeri 39).
    private static readonly string[] _addresses = [NewAddress, "toinen@edu.xamk.fi", "joku@gmail.com", "eka.admin@xamk.fi"];

    private readonly PelihuoneApiFactory _factory;
    private readonly ApiClient _api;

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec005KirjautuminenTests(PelihuoneApiFactory factory)
    {
        _factory = factory;
        _api = new ApiClient(factory.CreateRecordingClient());
    }

    /// <inheritdoc />
    public Task InitializeAsync() => _factory.ResetAsync();

    /// <inheritdoc />
    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task PyydaKoodi_SallittuDomain_LahteeKuusinumeroinenKoodi()
    {
        // spec 005 kriteeri 1
        HttpResponseMessage response = await RequestCode(NewAddress);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        (string to, string code) = Assert.Single(_factory.Mail.Sent);
        Assert.Equal(NewAddress, to);
        Assert.Matches(@"^\d{6}$", code);
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task PyydaKoodi_Vastaus_EiKoodiaEikaOsoitetta()
    {
        // spec 005 kriteeri 2
        string body = await (await RequestCode(NewAddress)).Content.ReadAsStringAsync();

        Assert.DoesNotContain(_factory.Mail.LastCodeFor(NewAddress), body);
        Assert.DoesNotContain("@", body);
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task PyydaKoodi_TunnettuJaTuntematon_SamaVastaus()
    {
        // spec 005 kriteeri 3
        await LoginNewAsync(NewAddress);

        HttpResponseMessage known = await RequestCode(NewAddress);
        HttpResponseMessage unknown = await RequestCode("toinen@edu.xamk.fi");

        Assert.Equal(known.StatusCode, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task PyydaKoodi_KieltyDomain_HylkaaDomainEiSallittu()
    {
        // spec 005 kriteeri 4
        await ApiClient.AssertError(await RequestCode("joku@gmail.com"), HttpStatusCode.Forbidden, "domain-ei-sallittu");

        Assert.Empty(_factory.Mail.Sent);
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task PyydaKoodi_IsotKirjaimetJaValit_Normalisoidaan()
    {
        // spec 005 kriteeri 5
        Assert.Equal(HttpStatusCode.Accepted, (await RequestCode("  Uusi@EDU.Xamk.fi ")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Login(NewAddress, _factory.Mail.LastCodeFor(NewAddress))).StatusCode);
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task PyydaKoodi_RikkinainenOsoite_HylkaaVirheellinenArvo()
    {
        // spec 005 kriteeri 6
        await ApiClient.AssertError(await RequestCode("ei-osoite"), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task PyydaKoodi_OsoitePuuttuu_HylkaaVirheellinenPyynto()
    {
        // spec 005 kriteeri 7
        await ApiClient.AssertError(await _api.SendRaw(HttpMethod.Post, "/api/v1/kirjautuminen/koodi", null, "{}"), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task PyydaKoodi_NeljasIkkunassa_HylkaaLiianMontaPyyntoa()
    {
        // spec 005 kriteeri 8
        await RequestThreeAsync();

        HttpResponseMessage fourth = await RequestCode(NewAddress);

        await ApiClient.AssertError(fourth, HttpStatusCode.TooManyRequests, "liian-monta-pyyntoa");
        Assert.Equal(TimeSpan.FromMinutes(15), fourth.Headers.RetryAfter?.Delta);
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task PyydaKoodi_IkkunanJalkeen_Onnistuu()
    {
        // spec 005 kriteeri 9
        await RequestThreeAsync();
        _factory.Clock.Set(Times.Monday(8, 15));

        Assert.Equal(HttpStatusCode.Accepted, (await RequestCode(NewAddress)).StatusCode);
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task PyydaKoodi_Tietokanta_VainTiiviste()
    {
        // spec 005 kriteeri 10
        await RequestCode(NewAddress);
        string code = _factory.Mail.LastCodeFor(NewAddress);

        string stored = await _factory.ReadAsync(db => db.LoginCodes.Select(c => c.CodeHash).SingleAsync());

        Assert.DoesNotContain(code, stored);
        Assert.Matches("^[0-9a-f]{64}$", stored);
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Kirjaudu_VanhempiKoodi_VainUusinKelpaa()
    {
        // spec 005 kriteeri 11
        await RequestCode(NewAddress);
        string first = _factory.Mail.LastCodeFor(NewAddress);
        await RequestCode(NewAddress);
        string second = _factory.Mail.LastCodeFor(NewAddress);

        await ApiClient.AssertError(await Login(NewAddress, first), HttpStatusCode.Unauthorized, "koodi-virheellinen");
        Assert.Equal(HttpStatusCode.OK, (await Login(NewAddress, second)).StatusCode);
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Kirjaudu_OikeaKoodi_IstuntoJaKayttaja()
    {
        // spec 005 kriteeri 12
        await RequestCode(NewAddress);

        HttpResponseMessage response = await Login(NewAddress, _factory.Mail.LastCodeFor(NewAddress));
        JsonElement body = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", body.GetProperty("istunto").GetString());
        Assert.NotEqual(Guid.Empty, body.GetProperty("kayttaja").GetProperty("id").GetGuid());
        Assert.Equal("opiskelija", body.GetProperty("kayttaja").GetProperty("rooli").GetString());
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task Kirjaudu_UusiOsoite_LuoOpiskelijanIlmanNimea()
    {
        // spec 005 kriteeri 13
        string token = await LoginNewAsync(NewAddress);

        JsonElement account = await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/oma", token));

        Assert.Equal("opiskelija", account.GetProperty("rooli").GetString());
        Assert.False(account.TryGetProperty("nayttonimi", out _));
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Kirjaudu_EnsimmainenAdmin_RooliAdmin()
    {
        // spec 005 kriteeri 14
        await _factory.ReinitializeAsync();

        string token = await LoginNewAsync(_factory.InitialAdminEmail);

        Assert.Equal("admin", (await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/oma", token))).GetProperty("rooli").GetString());
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task Kirjaudu_VaaraKoodi_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteeri 15
        await RequestCode(NewAddress);

        await ApiClient.AssertError(await Login(NewAddress, WrongCode()), HttpStatusCode.Unauthorized, "koodi-virheellinen");
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Kirjaudu_KoodiVanhentunut_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteeri 16
        await RequestCode(NewAddress);
        _factory.Clock.Set(Times.Monday(8, 10));

        await ApiClient.AssertError(await Login(NewAddress, _factory.Mail.LastCodeFor(NewAddress)), HttpStatusCode.Unauthorized, "koodi-virheellinen");
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Kirjaudu_SamaKoodiKahdesti_ToinenHylataan()
    {
        // spec 005 kriteeri 17
        await RequestCode(NewAddress);
        string code = _factory.Mail.LastCodeFor(NewAddress);

        Assert.Equal(HttpStatusCode.OK, (await Login(NewAddress, code)).StatusCode);
        await ApiClient.AssertError(await Login(NewAddress, code), HttpStatusCode.Unauthorized, "koodi-virheellinen");
    }

    /// <summary>Kriteeri 18.</summary>
    [Fact]
    [Criterion(18)]
    public async Task Kirjaudu_ViisiVaaraaYritysta_OikeakaanEiKelpaa()
    {
        // spec 005 kriteeri 18
        await RequestCode(NewAddress);
        for (int attempt = 0; attempt < 5; attempt++)
        {
            await Login(NewAddress, WrongCode());
        }

        await ApiClient.AssertError(await Login(NewAddress, _factory.Mail.LastCodeFor(NewAddress)), HttpStatusCode.Unauthorized, "koodi-virheellinen");
    }

    /// <summary>Kriteeri 19.</summary>
    [Fact]
    [Criterion(19)]
    public async Task Kirjaudu_ToisenOsoitteenKoodi_HylkaaKoodiVirheellinen()
    {
        // spec 005 kriteeri 19
        await RequestCode("toinen@edu.xamk.fi");
        await RequestCode(NewAddress);

        await ApiClient.AssertError(await Login(NewAddress, _factory.Mail.LastCodeFor("toinen@edu.xamk.fi")), HttpStatusCode.Unauthorized, "koodi-virheellinen");
    }

    /// <summary>Kriteeri 20.</summary>
    [Fact]
    [Criterion(20)]
    public async Task Kirjaudu_KoodiPuuttuu_HylkaaVirheellinenPyynto()
    {
        // spec 005 kriteeri 20
        await ApiClient.AssertError(
            await _api.SendRaw(HttpMethod.Post, "/api/v1/kirjautuminen", null, """{ "sahkoposti": "uusi@edu.xamk.fi" }"""),
            HttpStatusCode.BadRequest,
            "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 21.</summary>
    [Fact]
    [Criterion(21)]
    public async Task Kirjaudu_KaksiLaitetta_KaksiToimivaaIstuntoa()
    {
        // spec 005 kriteeri 21
        string phone = await LoginNewAsync(NewAddress);
        string laptop = await LoginNewAsync(NewAddress);

        Assert.NotEqual(phone, laptop);
        Assert.Equal(HttpStatusCode.OK, (await _api.Send(HttpMethod.Get, "/api/v1/oma", phone)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.Send(HttpMethod.Get, "/api/v1/oma", laptop)).StatusCode);
    }

    /// <summary>Kriteeri 22.</summary>
    [Fact]
    [Criterion(22)]
    public async Task OmaTili_Istunnolla_KentatIlmanSahkopostia()
    {
        // spec 005 kriteeri 22
        HttpResponseMessage response = await _api.Send(HttpMethod.Get, "/api/v1/oma", _factory.Token123);
        JsonElement account = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(_factory.User123, account.GetProperty("id").GetGuid());
        Assert.Equal("Pelaaja 123", account.GetProperty("nayttonimi").GetString());
        Assert.Equal("opiskelija", account.GetProperty("rooli").GetString());
        Assert.Equal(1, account.GetProperty("hyvaksyttySaantoversio").GetInt32());
        Assert.Equal(1, account.GetProperty("voimassaOlevaSaantoversio").GetInt32());
        Assert.DoesNotContain("@", await response.Content.ReadAsStringAsync());
    }

    /// <summary>Kriteeri 23.</summary>
    [Fact]
    [Criterion(23)]
    public async Task OmaTili_TuntematonIstunto_HylkaaIstuntoVanhentunut()
    {
        // spec 005 kriteeri 23
        await ApiClient.AssertError(await _api.Send(HttpMethod.Get, "/api/v1/oma", "ei-tallaista-istuntoa"), HttpStatusCode.Unauthorized, "istunto-vanhentunut");
    }

    /// <summary>Kriteeri 24.</summary>
    [Fact]
    [Criterion(24)]
    public async Task OmaTili_24TuntiaKayttamatta_HylkaaIstuntoVanhentunut()
    {
        // spec 005 kriteeri 24
        string token = await LoginNewAsync(NewAddress);
        _factory.Clock.Set(Times.Monday(8).AddHours(24));

        await ApiClient.AssertError(await _api.Send(HttpMethod.Get, "/api/v1/oma", token), HttpStatusCode.Unauthorized, "istunto-vanhentunut");
    }

    /// <summary>Kriteeri 25.</summary>
    [Fact]
    [Criterion(25)]
    public async Task OmaTili_KaytetaanVali20Tuntia_PysyyVoimassa()
    {
        // spec 005 kriteeri 25
        string token = await LoginNewAsync(NewAddress);

        _factory.Clock.Set(Times.Monday(8).AddHours(20));
        HttpResponseMessage at20 = await _api.Send(HttpMethod.Get, "/api/v1/oma", token);
        _factory.Clock.Set(Times.Monday(8).AddHours(40));
        HttpResponseMessage at40 = await _api.Send(HttpMethod.Get, "/api/v1/oma", token);

        Assert.Equal(HttpStatusCode.OK, at20.StatusCode);
        Assert.Equal(HttpStatusCode.OK, at40.StatusCode);
    }

    /// <summary>Kriteeri 26.</summary>
    [Fact]
    [Criterion(26)]
    public async Task KirjauduUlos_YksiLaite_ToinenToimiiYha()
    {
        // spec 005 kriteeri 26
        string phone = await LoginNewAsync(NewAddress);
        string laptop = await LoginNewAsync(NewAddress);

        Assert.Equal(HttpStatusCode.NoContent, (await _api.Send(HttpMethod.Post, "/api/v1/uloskirjautuminen", phone)).StatusCode);
        await ApiClient.AssertError(await _api.Send(HttpMethod.Get, "/api/v1/oma", phone), HttpStatusCode.Unauthorized, "istunto-vanhentunut");
        Assert.Equal(HttpStatusCode.OK, (await _api.Send(HttpMethod.Get, "/api/v1/oma", laptop)).StatusCode);
    }

    /// <summary>Kriteeri 27.</summary>
    [Fact]
    [Criterion(27)]
    public async Task KirjauduUlos_IlmanIstuntoa_HylkaaKirjautuminenPuuttuu()
    {
        // spec 005 kriteeri 27
        await ApiClient.AssertError(await _api.Send(HttpMethod.Post, "/api/v1/uloskirjautuminen", null), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 28.</summary>
    [Fact]
    [Criterion(28)]
    public async Task Kirjaudu_Tietokanta_IstunnostaVainTiiviste()
    {
        // spec 005 kriteeri 28
        string token = await LoginNewAsync(NewAddress);

        List<string> stored = await _factory.ReadAsync(db => db.Sessions.Select(s => s.TokenHash).ToListAsync());

        Assert.DoesNotContain(token, stored);
        Assert.All(stored, hash => Assert.Matches("^[0-9a-f]{64}$", hash));
    }

    /// <summary>Kriteeri 29.</summary>
    [Fact]
    [Criterion(29)]
    public async Task OmaTili_IlmanIstuntoa_HylkaaKirjautuminenPuuttuu()
    {
        // spec 005 kriteeri 29
        await ApiClient.AssertError(await _api.Send(HttpMethod.Get, "/api/v1/oma", null), HttpStatusCode.Unauthorized, "kirjautuminen-puuttuu");
    }

    /// <summary>Kriteeri 30.</summary>
    [Fact]
    [Criterion(30)]
    public async Task AsetaNimi_Kelvollinen_NakyyOmallaTililla()
    {
        // spec 005 kriteeri 30
        string token = await LoginNewAsync(NewAddress);

        HttpResponseMessage set = await SetName(token, "Pelaaja X");
        JsonElement account = await ApiClient.Json(await _api.Send(HttpMethod.Get, "/api/v1/oma", token));

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.Equal("Pelaaja X", account.GetProperty("nayttonimi").GetString());
    }

    /// <summary>Kriteeri 31.</summary>
    [Fact]
    [Criterion(31)]
    public async Task AsetaNimi_YksiMerkki_HylkaaVirheellinenArvo()
    {
        // spec 005 kriteeri 31
        await ApiClient.AssertError(await SetName(_factory.Token123, "X"), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 32.</summary>
    [Fact]
    [Criterion(32)]
    public async Task AsetaNimi_Sahkopostiosoite_HylkaaVirheellinenArvo()
    {
        // spec 005 kriteeri 32
        await ApiClient.AssertError(await SetName(_factory.Token123, NewAddress), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
    }

    /// <summary>Kriteeri 33.</summary>
    [Fact]
    [Criterion(33)]
    public async Task Hyvaksy_VoimassaOlevaVersio_Kirjataan()
    {
        // spec 005 kriteeri 33
        string token = await LoginNewAsync(NewAddress);

        JsonElement account = await ApiClient.Json(await _api.Send(HttpMethod.Post, "/api/v1/oma/saannot-hyvaksytty", token));

        Assert.Equal(1, account.GetProperty("hyvaksyttySaantoversio").GetInt32());
    }

    /// <summary>Kriteeri 34.</summary>
    [Fact]
    [Criterion(34)]
    public async Task Varaa_UusiKayttaja_VastaNimenJaHyvaksynnanJalkeen()
    {
        // spec 005 kriteeri 34
        string token = await LoginNewAsync(NewAddress);

        await ApiClient.AssertError(await _api.Book(token, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "nayttonimi-puuttuu");
        await SetName(token, "Uusi Pelaaja");
        await ApiClient.AssertError(await _api.Book(token, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "saannot-hyvaksymatta");
        await _api.Send(HttpMethod.Post, "/api/v1/oma/saannot-hyvaksytty", token);
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(token, "PC-4", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 35.</summary>
    [Fact]
    [Criterion(35)]
    public async Task Varaa_UusiSaantoversio_VastaUudenHyvaksynnanJalkeen()
    {
        // spec 005 kriteeri 35
        await _factory.ChangeAsync(async db =>
        {
            RoomGuidelines current = await db.Guidelines.SingleAsync();
            db.Guidelines.Add(current.Revise("Uudet säännöt: ei ruokaa koneilla.", null, null, _factory.Clock.Now()).Value);
        });

        await ApiClient.AssertError(await _api.Book(_factory.Token123, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.UnprocessableEntity, "saannot-hyvaksymatta");
        JsonElement account = await ApiClient.Json(await _api.Send(HttpMethod.Post, "/api/v1/oma/saannot-hyvaksytty", _factory.Token123));
        Assert.Equal(2, account.GetProperty("hyvaksyttySaantoversio").GetInt32());
        Assert.Equal(HttpStatusCode.Created, (await _api.Book(_factory.Token123, "PC-4", Times.Monday(10), Times.Monday(11))).StatusCode);
    }

    /// <summary>Kriteeri 36.</summary>
    [Fact]
    [Criterion(36)]
    public async Task Hyvaksy_EiJulkaistujaSaantoja_HylkaaEiLoydy()
    {
        // spec 005 kriteeri 36
        await _factory.ChangeAsync(db => db.Guidelines.ExecuteDeleteAsync());

        await ApiClient.AssertError(await _api.Send(HttpMethod.Post, "/api/v1/oma/saannot-hyvaksytty", _factory.Token123), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 37.</summary>
    [Fact]
    [Criterion(37)]
    public async Task Jarjesta_KoodillaKirjautunutOpiskelija_HylkaaEiOikeutta()
    {
        // spec 005 kriteeri 37
        string token = await LoginNewAsync(NewAddress);

        await ApiClient.AssertError(await _api.Organize(token, Times.Tuesday(13), Times.Tuesday(16)), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 38.</summary>
    [Fact]
    [Criterion(38)]
    public async Task Jarjesta_RooliMuuttuuAdminiksi_VoimaanSeuraavassaPyynnossa()
    {
        // spec 005 kriteeri 38
        string token = await LoginNewAsync(NewAddress);
        await _api.Send(HttpMethod.Get, "/api/v1/oma", token);

        await _factory.ChangeAsync(async db => (await db.Users.SingleAsync(u => u.Email == Email.Create(NewAddress).Value)).AssignRole(Role.Admin));

        Assert.Equal(HttpStatusCode.Created, (await _api.Organize(token, Times.Tuesday(13), Times.Tuesday(16))).StatusCode);
    }

    /// <summary>Kriteeri 39.</summary>
    [Fact]
    [Criterion(39)]
    public async Task Loki_KokoSpec_EiSahkopostiaEikaKoodia()
    {
        // spec 005 kriteeri 39: tämä testi tekee itse koko kulun ja tarkistaa sitten kaikki tähän mennessä kaapatut lokirivit.
        string token = await LoginNewAsync(NewAddress);
        await Login(NewAddress, WrongCode());
        await RequestCode("joku@gmail.com");
        await _api.Send(HttpMethod.Post, "/api/v1/uloskirjautuminen", token);

        string[] codes = _factory.Mail.Sent.Select(m => m.Code).ToArray();
        string[] lines = _factory.Logs.Lines.ToArray();

        Assert.NotEmpty(codes);
        Assert.NotEmpty(lines);
        Assert.All(lines, line =>
        {
            Assert.DoesNotContain(_addresses, address => line.Contains(address, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(codes, code => line.Contains(code, StringComparison.Ordinal));
        });
    }

    /// <summary>Kriteeri 40.</summary>
    [Fact]
    [Criterion(40)]
    public async Task Sahkoposti_VainKirjautumiskoodi_EiVarauksestaEikaTapahtumasta()
    {
        // spec 005 kriteeri 40
        Guid booking = (await ApiClient.Json(await _api.Book(_factory.Token123, "PC-4", Times.Tuesday(13), Times.Tuesday(14)))).GetProperty("id").GetGuid();
        await _api.Book(_factory.Token456, "PC-5", Times.Tuesday(13), Times.Tuesday(14));
        await _api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{booking}", _factory.Token123);
        await _api.Organize(_factory.Token900, Times.Tuesday(13), Times.Tuesday(16));
        Assert.Empty(_factory.Mail.Sent);

        await RequestCode(NewAddress);

        Assert.Single(_factory.Mail.Sent);
    }

    /// <summary>Kriteeri 41.</summary>
    [Fact]
    [Criterion(41)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 005 kriteeri 41
        string token = await LoginNewAsync(NewAddress);
        await SetName(token, "Pelaaja X");
        await _api.Send(HttpMethod.Post, "/api/v1/oma/saannot-hyvaksytty", token);
        await _api.Send(HttpMethod.Get, "/api/v1/oma", token);
        await Login(NewAddress, WrongCode());
        await RequestCode("joku@gmail.com");

        Assert.All(_factory.ResponseBodies, Privacy.AssertClean);
    }

    private Task<HttpResponseMessage> RequestCode(string email) =>
        _api.Send(HttpMethod.Post, "/api/v1/kirjautuminen/koodi", null, new { sahkoposti = email });

    private Task<HttpResponseMessage> Login(string email, string code) =>
        _api.Send(HttpMethod.Post, "/api/v1/kirjautuminen", null, new { sahkoposti = email, koodi = code });

    private Task<HttpResponseMessage> SetName(string token, string name) =>
        _api.Send(HttpMethod.Put, "/api/v1/oma/nayttonimi", token, new { nayttonimi = name });

    private async Task<string> LoginNewAsync(string email)
    {
        Assert.Equal(HttpStatusCode.Accepted, (await RequestCode(email)).StatusCode);
        HttpResponseMessage response = await Login(email, _factory.Mail.LastCodeFor(email));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("istunto").GetString()!;
    }

    private async Task RequestThreeAsync()
    {
        for (int request = 0; request < 3; request++)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await RequestCode(NewAddress)).StatusCode);
        }
    }

    private string WrongCode()
    {
        // Aina eri kuin lähetetty koodi.
        string sent = _factory.Mail.Sent.IsEmpty ? "000000" : _factory.Mail.Sent.Last().Code;
        return sent == "000000" ? "000001" : "000000";
    }
}
