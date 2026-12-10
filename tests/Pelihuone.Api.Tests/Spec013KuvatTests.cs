using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 013: Kuvat tilasta ja pohjapiirros. Kriteerit 1–11 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001, ei kuvia. Testikuvat ovat pieniä tavutaulukoita, joiden alku on kelvollinen PNG tai JPEG.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec013KuvatTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec013KuvatTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Lataa_Admin_KuvanTiedot()
    {
        // spec 013 kriteeri 1
        HttpResponseMessage response = await Upload(T900, Png(100), "tila", "Pelihuone ovelta");
        JsonElement image = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("tila", image.GetProperty("laji").GetString());
        Assert.Equal("Pelihuone ovelta", image.GetProperty("kuvateksti").GetString());
        Assert.Equal("image/png", image.GetProperty("tyyppi").GetString());
        Assert.Equal(100, image.GetProperty("koko").GetInt64());
        Assert.Equal("2027-01-11T06:00:00Z", image.GetProperty("lisatty").GetString());
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Hae_Vierailija_ListaJaTavut()
    {
        // spec 013 kriteeri 2
        byte[] png = Png(100);
        Guid id = await UploadIdAsync(png, "tila");

        JsonElement[] list = await ListAsync(null);
        HttpResponseMessage file = await Api.Send(HttpMethod.Get, $"/api/v1/kuvat/{id}", null);

        Assert.Equal(id, Assert.Single(list).GetProperty("id").GetGuid());
        Assert.False(list[0].TryGetProperty("tavut", out _));
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(png, await file.Content.ReadAsByteArrayAsync());
        Assert.NotNull(file.Headers.CacheControl);
        Assert.NotNull(file.Headers.ETag);
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task Pohjapiirros_Toinen_KorvaaEnsimmaisen()
    {
        // spec 013 kriteeri 3
        Guid first = await UploadIdAsync(Png(100), "pohjapiirros");
        Guid second = await UploadIdAsync(Jpeg(120), "pohjapiirros");

        Assert.Equal(second, Assert.Single(await ListAsync(null)).GetProperty("id").GetGuid());
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, $"/api/v1/kuvat/{first}", null), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task Lataa_TekstiaKuvanNimella_HylkaaVirheellinenKuva()
    {
        // spec 013 kriteeri 4
        await ApiClient.AssertError(await Upload(T900, Encoding.UTF8.GetBytes("ei kuva, vaan tekstiä"), "tila", null), HttpStatusCode.UnprocessableEntity, "virheellinen-kuva");
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Lataa_YliEnimmaiskoon_HylkaaKuvaLiianSuuri()
    {
        // spec 013 kriteeri 5
        await ApiClient.AssertError(await Upload(T900, Png((5 * 1024 * 1024) + 1), "tila", null), HttpStatusCode.UnprocessableEntity, "kuva-liian-suuri");

        Factory.Settings.ImageMaxBytesOverride = 1024 * 1024;
        await ApiClient.AssertError(await Upload(T900, Png(2 * 1024 * 1024), "tila", null), HttpStatusCode.UnprocessableEntity, "kuva-liian-suuri");
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Lataa_YksitoistaKuvaa_HylkaaKuviaLiikaa()
    {
        // spec 013 kriteeri 6
        for (int i = 0; i < 10; i++)
        {
            await UploadIdAsync(Png(50), "tila");
        }

        await ApiClient.AssertError(await Upload(T900, Png(50), "tila", null), HttpStatusCode.Conflict, "kuvia-liikaa");
        Assert.Equal(HttpStatusCode.Created, (await Upload(T900, Png(50), "pohjapiirros", null)).StatusCode);
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task Lataa_PitkaKuvatekstiTaiTuntematonLaji_Hylataan()
    {
        // spec 013 kriteeri 7
        await ApiClient.AssertError(await Upload(T900, Png(50), "tila", new string('a', 201)), HttpStatusCode.UnprocessableEntity, "virheellinen-arvo");
        await ApiClient.AssertError(await Upload(T900, Png(50), "logo", null), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task Poista_Admin_KuvaKatoaa()
    {
        // spec 013 kriteeri 8
        Guid id = await UploadIdAsync(Png(50), "tila");

        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/kuvat/{id}", T900)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Api.Send(HttpMethod.Get, $"/api/v1/kuvat/{id}", null)).StatusCode);
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/kuvat/{Guid.NewGuid()}", T900), HttpStatusCode.NotFound, "ei-loydy");
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Kuvat_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 013 kriteeri 9
        Guid id = await UploadIdAsync(Png(50), "tila");

        await ApiClient.AssertError(await Upload(T123, Png(50), "tila", null), HttpStatusCode.Forbidden, "ei-oikeutta");
        await ApiClient.AssertError(await Api.Send(HttpMethod.Delete, $"/api/v1/kuvat/{id}", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Hae_LajillaPohjapiirros_VainPohjapiirros()
    {
        // spec 013 kriteeri 10
        await UploadIdAsync(Png(50), "tila");
        Guid floorPlan = await UploadIdAsync(Png(60), "pohjapiirros");

        Assert.Equal(floorPlan, Assert.Single(await ListAsync("pohjapiirros")).GetProperty("id").GetGuid());
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Vastaukset_Kaikki_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 013 kriteeri 11
        Guid id = await UploadIdAsync(Png(50), "tila");
        await ListAsync(null);
        await Api.Send(HttpMethod.Get, $"/api/v1/kuvat/{id}", null);

        AssertAllResponsesClean();
    }

    private static byte[] Png(int length) => WithHeader(length, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

    private static byte[] Jpeg(int length) => WithHeader(length, [0xFF, 0xD8, 0xFF, 0xE0]);

    private static byte[] WithHeader(int length, byte[] header)
    {
        byte[] data = new byte[length];
        header.CopyTo(data, 0);
        return data;
    }

    private Task<HttpResponseMessage> Upload(string token, byte[] data, string kind, string? caption)
    {
        MultipartFormDataContent form = new();
        ByteArrayContent file = new(data);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "tiedosto", "kuva.png");
        form.Add(new StringContent(kind), "laji");
        if (caption is not null)
        {
            form.Add(new StringContent(caption), "kuvateksti");
        }

        return Api.SendContent(HttpMethod.Post, "/api/v1/kuvat", token, form);
    }

    private async Task<Guid> UploadIdAsync(byte[] data, string kind)
    {
        HttpResponseMessage response = await Upload(T900, data, kind, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement[]> ListAsync(string? kind)
    {
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, kind is null ? "/api/v1/kuvat" : $"/api/v1/kuvat?laji={kind}", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ApiClient.Json(response)).EnumerateArray().ToArray();
    }
}
