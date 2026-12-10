using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 015: Testikäyttäjät kehitykseen. Kriteerit 1–8 ja 10 kriteerinumeron järjestyksessä; kriteeri 9 on käyttöliittymän testi.
/// Lähtötila: spec 001, ja API käynnistyy kehitysympäristössä testikäyttäjien kanssa (ADR 0009).
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec015TestikayttajatTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>, IDisposable
{
    private readonly ConcurrentQueue<string> _bodies = new();
    private readonly WebApplicationFactory<Program> _development;
    private readonly WebApplicationFactory<Program> _production;
    private readonly ApiClient _dev;
    private readonly ApiClient _prod;

    /// <summary>
    /// Luo testit: sama tietokanta ja kello, mutta yksi isäntä kehitysympäristössä ja toinen tuotannossa.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec015TestikayttajatTests(PelihuoneApiFactory factory)
        : base(factory)
    {
        _development = factory.WithWebHostBuilder(builder => WithTestAccounts(builder.UseEnvironment("Development")));
        _production = factory.WithWebHostBuilder(builder => WithTestAccounts(builder.UseEnvironment("Production")));
        _dev = new ApiClient(_development.CreateDefaultClient(new RecordingHandler(_bodies)));
        _prod = new ApiClient(_production.CreateDefaultClient(new RecordingHandler(_bodies)));
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Listaa_Kehitys_TunnusNimiJaRooli()
    {
        // spec 015 kriteeri 1
        HttpResponseMessage response = await _dev.Send(HttpMethod.Get, "/api/v1/kehitys/testikayttajat", null);
        JsonElement[] accounts = [.. (await ApiClient.Json(response)).EnumerateArray()];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["opiskelija", "opiskelija2", "admin"], accounts.Select(a => a.GetProperty("tunnus").GetString()));
        Assert.Equal("Testiopiskelija", accounts[0].GetProperty("nayttonimi").GetString());
        Assert.Equal("admin", accounts[2].GetProperty("rooli").GetString());
        Assert.Equal(3, accounts[0].EnumerateObject().Count());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Kirjaudu_Opiskelija_IstuntoIlmanKoodia()
    {
        // spec 015 kriteeri 2
        HttpResponseMessage response = await SignIn("opiskelija");
        JsonElement body = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("istunto").GetString()));
        Assert.Equal("opiskelija", body.GetProperty("kayttaja").GetProperty("rooli").GetString());
        Assert.Equal("Testiopiskelija", body.GetProperty("kayttaja").GetProperty("nayttonimi").GetString());
        Assert.Empty(Factory.Mail.Messages);
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Kirjaudu_EnsimmainenKerta_VoiVarataHeti()
    {
        // spec 015 kriteeri 3
        string token = await TokenAsync("opiskelija");

        JsonElement account = await ApiClient.Json(await _dev.Send(HttpMethod.Get, "/api/v1/oma", token));
        HttpResponseMessage booked = await _dev.Book(token, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal("Testiopiskelija", account.GetProperty("nayttonimi").GetString());
        Assert.Equal(account.GetProperty("voimassaOlevaSaantoversio").GetInt32(), account.GetProperty("hyvaksyttySaantoversio").GetInt32());
        Assert.Equal(HttpStatusCode.Created, booked.StatusCode);
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Kirjaudu_Uudelleen_SamaKayttajaUusiIstunto()
    {
        // spec 015 kriteeri 4
        JsonElement first = await ApiClient.Json(await SignIn("opiskelija"));
        int users = await Factory.ReadAsync(db => Task.FromResult(db.Users.Count()));

        JsonElement second = await ApiClient.Json(await SignIn("opiskelija"));

        Assert.Equal(first.GetProperty("kayttaja").GetProperty("id").GetGuid(), second.GetProperty("kayttaja").GetProperty("id").GetGuid());
        Assert.NotEqual(first.GetProperty("istunto").GetString(), second.GetProperty("istunto").GetString());
        Assert.Equal(users, await Factory.ReadAsync(db => Task.FromResult(db.Users.Count())));
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Kirjaudu_Admin_AdmininReittiOnnistuu()
    {
        // spec 015 kriteeri 5
        HttpResponseMessage response = await SignIn("admin");
        JsonElement body = await ApiClient.Json(response);
        string token = body.GetProperty("istunto").GetString()!;

        HttpResponseMessage users = await _dev.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=Testi", token);

        Assert.Equal("admin", body.GetProperty("kayttaja").GetProperty("rooli").GetString());
        Assert.Equal(HttpStatusCode.OK, users.StatusCode);
        Assert.Contains("Testiadmin", await users.Content.ReadAsStringAsync());
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Kirjaudu_TuntematonTaiPuuttuvaTunnus_Hylkaa()
    {
        // spec 015 kriteeri 6
        await ApiClient.AssertError(await SignIn("ei-ole"), HttpStatusCode.NotFound, "ei-loydy");
        await ApiClient.AssertError(await _dev.Send(HttpMethod.Post, "/api/v1/kehitys/kirjautuminen", null, new { }), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Kirjaudu_Tuotanto_ReittejaEiOleEikaKayttajaaSynny()
    {
        // spec 015 kriteeri 7: tuotannon konfiguraatiossakin on testikäyttäjät, mutta ympäristö ei ole Development.
        int users = await Factory.ReadAsync(db => Task.FromResult(db.Users.Count()));

        await ApiClient.AssertError(await _prod.Send(HttpMethod.Get, "/api/v1/kehitys/testikayttajat", null), HttpStatusCode.NotFound, "ei-loydy");
        await ApiClient.AssertError(
            await _prod.Send(HttpMethod.Post, "/api/v1/kehitys/kirjautuminen", null, new { tunnus = "admin" }), HttpStatusCode.NotFound, "ei-loydy");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/kehitys/testikayttajat", null), HttpStatusCode.NotFound, "ei-loydy");

        Assert.Equal(users, await Factory.ReadAsync(db => Task.FromResult(db.Users.Count())));
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Kirjaudu_TestikayttajaNoudattaaSaantoja()
    {
        // spec 015 kriteeri 8
        JsonElement student = await ApiClient.Json(await SignIn("opiskelija"));
        string studentToken = student.GetProperty("istunto").GetString()!;
        Guid studentId = student.GetProperty("kayttaja").GetProperty("id").GetGuid();
        HttpResponseMessage suspended = await Api.Send(HttpMethod.Post, "/api/v1/estot", T900, new
        {
            kayttaja = studentId,
            alku = Times.Iso(Times.Monday(8)),
            loppu = Times.Iso(Times.Local(2027, 1, 13, 0)),
            syy = "Testi",
        });
        Assert.Equal(HttpStatusCode.Created, suspended.StatusCode);
        await ApiClient.AssertError(await _dev.Book(studentToken, "PC-4", Times.Monday(10), Times.Monday(11)), HttpStatusCode.Forbidden, "kayttaja-estetty");

        Guid adminId = (await ApiClient.Json(await SignIn("admin"))).GetProperty("kayttaja").GetProperty("id").GetGuid();
        HttpResponseMessage demoted = await Api.Send(HttpMethod.Put, $"/api/v1/kayttajat/{adminId}/rooli", T900, new { rooli = "opiskelija" });
        Assert.Equal(HttpStatusCode.OK, demoted.StatusCode);
        Assert.Equal("admin", (await ApiClient.Json(await SignIn("admin"))).GetProperty("kayttaja").GetProperty("rooli").GetString());
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 015 kriteeri 10
        await _dev.Send(HttpMethod.Get, "/api/v1/kehitys/testikayttajat", null);
        string token = await TokenAsync("admin");
        await _dev.Send(HttpMethod.Get, "/api/v1/oma", token);
        await _dev.Send(HttpMethod.Get, "/api/v1/kayttajat?haku=Testi", token);
        await SignIn("ei-ole");
        await _prod.Send(HttpMethod.Post, "/api/v1/kehitys/kirjautuminen", null, new { tunnus = "admin" });

        Assert.NotEmpty(_bodies);
        Assert.All(_bodies, Privacy.AssertClean);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _development.Dispose();
        _production.Dispose();
    }

    private static IWebHostBuilder WithTestAccounts(IWebHostBuilder builder) => builder
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:0:Tunnus", "opiskelija")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:0:Nayttonimi", "Testiopiskelija")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:0:Rooli", "opiskelija")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:1:Tunnus", "opiskelija2")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:1:Nayttonimi", "Testiopiskelija 2")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:1:Rooli", "opiskelija")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:2:Tunnus", "admin")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:2:Nayttonimi", "Testiadmin")
        .UseSetting("Pelihuone:Kehitys:Testikayttajat:2:Rooli", "admin");

    private Task<HttpResponseMessage> SignIn(string key) => _dev.Send(HttpMethod.Post, "/api/v1/kehitys/kirjautuminen", null, new { tunnus = key });

    private async Task<string> TokenAsync(string key) => (await ApiClient.Json(await SignIn(key))).GetProperty("istunto").GetString()!;
}
