using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Specin API-testien yhteinen pohja: isäntä, asiakas, lähtötilan palautus ennen jokaista kriteeriä ja tavalliset pyynnöt.
/// </summary>
public abstract class SpecTestBase : IAsyncLifetime
{
    /// <summary>
    /// Luo pohjan.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    protected SpecTestBase(PelihuoneApiFactory factory)
    {
        Factory = factory;
        Api = new ApiClient(factory.CreateRecordingClient());
    }

    /// <summary>API-isäntä.</summary>
    protected PelihuoneApiFactory Factory { get; }

    /// <summary>Asiakas, joka tallentaa vastausten rungot.</summary>
    protected ApiClient Api { get; }

    /// <summary>Käyttäjän 123 istunto.</summary>
    protected string T123 => Factory.Token123;

    /// <summary>Käyttäjän 456 istunto.</summary>
    protected string T456 => Factory.Token456;

    /// <summary>Adminin 900 istunto.</summary>
    protected string T900 => Factory.Token900;

    /// <inheritdoc />
    public virtual Task InitializeAsync() => Factory.ResetAsync();

    /// <inheritdoc />
    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>
    /// Varaa ja palauttaa varauksen tunnisteen; varauksen pitää onnistua.
    /// </summary>
    /// <param name="token">Istunto.</param>
    /// <param name="station">Pelipiste.</param>
    /// <param name="start">Alku.</param>
    /// <param name="end">Loppu.</param>
    /// <param name="mode">Käyttötapa.</param>
    /// <returns>Varauksen tunniste.</returns>
    protected async Task<Guid> BookIdAsync(string token, string station, DateTimeOffset start, DateTimeOffset end, string? mode = null)
    {
        HttpResponseMessage response = await Api.Book(token, station, start, end, mode);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("id").GetGuid();
    }

    /// <summary>
    /// Lukee varauksen tilan omistajan istunnolla.
    /// </summary>
    /// <param name="token">Istunto.</param>
    /// <param name="bookingId">Varaus.</param>
    /// <returns>Varauksen runko.</returns>
    protected async Task<JsonElement> GetBookingAsync(string token, Guid bookingId) =>
        await ApiClient.Json(await Api.Send(HttpMethod.Get, $"/api/v1/varaukset/{bookingId}", token));

    /// <summary>
    /// Tietosuojatarkistus kaikille tämän isännän vastauksille (kielto 8).
    /// </summary>
    protected void AssertAllResponsesClean()
    {
        Assert.NotEmpty(Factory.ResponseBodies);
        Assert.All(Factory.ResponseBodies, Privacy.AssertClean);
    }
}
