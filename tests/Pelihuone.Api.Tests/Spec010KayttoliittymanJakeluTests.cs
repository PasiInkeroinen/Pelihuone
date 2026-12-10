using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 010 tehtävä 6: API jakaa käännetyn käyttöliittymän kansiosta <c>wwwroot/</c>, palauttaa <c>index.html</c>:n muille kuin
/// <c>/api</c>-poluille ja lähettää Content-Security-Policy-otsakkeen (ADR 0006). Käyttöliittymän kriteerit 1–46 ovat kansiossa <c>web/tests/</c>.
/// Testi luo oman <c>wwwroot</c>-kansion, jotta se ei riipu käyttöliittymän käännöksestä.
/// </summary>
public sealed class Spec010KayttoliittymanJakeluTests : IClassFixture<PelihuoneApiFactory>, IDisposable
{
    private const string IndexHtml = "<!doctype html><html lang=\"fi\"><body><div id=\"root\"></div><!-- pelihuone-index --></body></html>";
    private const string Script = "console.log(\"pelihuone\");";

    private readonly string _webRoot = Path.Combine(Path.GetTempPath(), $"pelihuone-wwwroot-{Guid.NewGuid():N}");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    /// <summary>
    /// Luo testit ja käännöstä vastaavan <c>wwwroot</c>-kansion.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec010KayttoliittymanJakeluTests(PelihuoneApiFactory factory)
    {
        Directory.CreateDirectory(Path.Combine(_webRoot, "assets"));
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexHtml);
        File.WriteAllText(Path.Combine(_webRoot, "assets", "index.js"), Script);
        _factory = factory.WithWebHostBuilder(builder => builder.UseWebRoot(_webRoot));
        _client = _factory.CreateClient();
    }

    /// <summary>Juuriosoite.</summary>
    [Fact]
    public async Task Hae_Juuri_IndexHtmlJaTurvaotsakkeet()
    {
        // spec 010 tehtävä 6
        HttpResponseMessage response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("pelihuone-index", await response.Content.ReadAsStringAsync());
        AssertSecurityHeaders(response);
    }

    /// <summary>Käyttöliittymän reitti, jota palvelimella ei ole tiedostona.</summary>
    /// <param name="path">React Routerin polku.</param>
    [Theory]
    [InlineData("/paiva/2027-01-11")]
    [InlineData("/admin/kayttajat")]
    [InlineData("/kirjaudu?paluu=%2Fomat")]
    public async Task Hae_KayttoliittymanReitti_IndexHtml(string path)
    {
        // spec 010 tehtävä 6: uudelleenlataus missä tahansa näkymässä palauttaa sovelluksen.
        HttpResponseMessage response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("pelihuone-index", await response.Content.ReadAsStringAsync());
        AssertSecurityHeaders(response);
    }

    /// <summary>Käännetty skripti.</summary>
    [Fact]
    public async Task Hae_StaattinenTiedosto_JaetaanSellaisenaan()
    {
        // spec 010 tehtävä 6
        HttpResponseMessage response = await _client.GetAsync("/assets/index.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Script, await response.Content.ReadAsStringAsync());
        Assert.Contains("javascript", response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Tuntematon rajapinnan polku.</summary>
    [Fact]
    public async Task Hae_TuntematonApiPolku_RajapinnanEiLoydy()
    {
        // spec 010 tehtävä 6: /api-polku ei koskaan palauta käyttöliittymää, vaan virheen samassa muodossa kuin muut (rajapinta.md, Virheet).
        HttpResponseMessage response = await _client.GetAsync("/api/v1/ei-tallaista");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("pelihuone-index", body);
        Assert.Equal("ei-loydy", JsonDocument.Parse(body).RootElement.GetProperty("syy").GetString());
    }

    /// <summary>Rajapinnan vastaus.</summary>
    [Fact]
    public async Task Hae_Rajapinta_VastaaJsoniaTurvaotsakkeilla()
    {
        // spec 010 tehtävä 6
        HttpResponseMessage response = await _client.GetAsync("/api/v1/pelipisteet");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.ValueKind);
        AssertSecurityHeaders(response);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        string policy = string.Join(";", response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("script-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.DoesNotContain("unsafe-inline", policy);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }
}
