using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Pyynnöt samassa muodossa kuin ihminen ne lähettäisi (arkkitehtuuri.md, Testit: testiprojekti on myös ajettava dokumentti).
/// </summary>
public sealed class ApiClient
{
    private readonly HttpClient _http;

    /// <summary>
    /// Luo asiakkaan.
    /// </summary>
    /// <param name="http">HTTP-asiakas.</param>
    public ApiClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// <c>POST /api/v1/varaukset</c>.
    /// </summary>
    /// <param name="token">Istuntotunniste tai <c>null</c> vierailijalle.</param>
    /// <param name="station">Pelipiste.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="mode">Käyttötapa.</param>
    /// <returns>Vastaus.</returns>
    public Task<HttpResponseMessage> Book(string? token, string station, DateTimeOffset start, DateTimeOffset end, string? mode = null) =>
        Send(HttpMethod.Post, "/api/v1/varaukset", token, new { pelipiste = station, alku = Times.Iso(start), loppu = Times.Iso(end), kayttotapa = mode });

    /// <summary>
    /// <c>POST /api/v1/tapahtumat</c> nimellä "Turnaus".
    /// </summary>
    /// <param name="token">Istuntotunniste.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <returns>Vastaus.</returns>
    public Task<HttpResponseMessage> Organize(string? token, DateTimeOffset start, DateTimeOffset end) =>
        Send(HttpMethod.Post, "/api/v1/tapahtumat", token, new { nimi = "Turnaus", kuvaus = "Kevään turnaus", alku = Times.Iso(start), loppu = Times.Iso(end) });

    /// <summary>
    /// Lähettää pyynnön JSON-rungolla.
    /// </summary>
    /// <param name="method">Metodi.</param>
    /// <param name="path">Polku.</param>
    /// <param name="token">Istuntotunniste tai <c>null</c>.</param>
    /// <param name="body">Runko tai <c>null</c>.</param>
    /// <returns>Vastaus.</returns>
    public Task<HttpResponseMessage> Send(HttpMethod method, string path, string? token, object? body = null)
    {
        HttpRequestMessage request = new(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return SendAsync(request, token);
    }

    /// <summary>
    /// Lähettää pyynnön valmiilla JSON-tekstillä (rikkinäiset pyynnöt).
    /// </summary>
    /// <param name="method">Metodi.</param>
    /// <param name="path">Polku.</param>
    /// <param name="token">Istuntotunniste tai <c>null</c>.</param>
    /// <param name="json">Runko.</param>
    /// <returns>Vastaus.</returns>
    public Task<HttpResponseMessage> SendRaw(HttpMethod method, string path, string? token, string json) =>
        SendAsync(new HttpRequestMessage(method, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") }, token);

    /// <summary>
    /// Lähettää pyynnön valmiilla rungolla, esim. kuvan lomakkeena (spec 013).
    /// </summary>
    /// <param name="method">Metodi.</param>
    /// <param name="path">Polku.</param>
    /// <param name="token">Istuntotunniste tai <c>null</c>.</param>
    /// <param name="content">Runko.</param>
    /// <returns>Vastaus.</returns>
    public Task<HttpResponseMessage> SendContent(HttpMethod method, string path, string? token, HttpContent content) =>
        SendAsync(new HttpRequestMessage(method, path) { Content = content }, token);

    /// <summary>
    /// Lukee vastauksen JSON-rungon.
    /// </summary>
    /// <param name="response">Vastaus.</param>
    /// <returns>Juurielementti.</returns>
    public static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    /// <summary>
    /// Varmistaa statuskoodin ja virheen syyn.
    /// </summary>
    /// <param name="response">Vastaus.</param>
    /// <param name="status">Odotettu statuskoodi.</param>
    /// <param name="reason">Odotettu <c>syy</c>.</param>
    /// <returns>Virheen runko.</returns>
    public static async Task<JsonElement> AssertError(HttpResponseMessage response, HttpStatusCode status, string reason)
    {
        JsonElement error = await Json(response);
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(reason, error.GetProperty("syy").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("viesti").GetString()));
        return error;
    }

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string? token)
    {
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return _http.SendAsync(request);
    }
}
