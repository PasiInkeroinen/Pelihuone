using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Users;
using System.Net;
using System.Text.Json;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Spec 011: Sähköposti-ilmoitukset. Kriteerit 1–17 kriteerinumeron järjestyksessä.
/// Lähtötila: spec 001; 123 suomeksi ja 456 englanniksi, molemmilla tapahtumailmoitukset päällä;
/// 789 opiskelija, jolla tapahtumailmoitukset pois. SMTP toimii.
/// </summary>
[TestCaseOrderer(CriterionOrderer.TypeName, CriterionOrderer.AssemblyName)]
public sealed class Spec011IlmoituksetTests : SpecTestBase, IClassFixture<PelihuoneApiFactory>
{
    private const string Address123 = "opiskelija123@example.test";
    private const string Address456 = "opiskelija456@example.test";
    private const string Address789 = "opiskelija789@example.test";
    private const string Address900 = "admin900@example.test";
    private const string Token789 = "testi-istunto-789";

    /// <summary>
    /// Luo testit.
    /// </summary>
    /// <param name="factory">API-isäntä.</param>
    public Spec011IlmoituksetTests(PelihuoneApiFactory factory)
        : base(factory)
    {
    }

    /// <inheritdoc />
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        Guid user789 = await Factory.AddUserAsync(Address789, Role.Student, "Pelaaja 789", Token789);
        await Factory.ChangeAsync(async db =>
        {
            (await db.Users.SingleAsync(u => u.Id == Factory.User456)).SetLanguage(Language.English);
            (await db.Users.SingleAsync(u => u.Id == user789)).SetEventNotifications(false);
        });
    }

    /// <summary>Kriteeri 1.</summary>
    [Fact]
    [Criterion(1)]
    public async Task Tapahtuma_PerututJaMuut_SaavatOmanViestinsa()
    {
        // spec 011 kriteeri 1
        await BookIdAsync(T123, "PC-4", Times.Tuesday(10), Times.Tuesday(11));

        Assert.Equal(HttpStatusCode.Created, (await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16))).StatusCode);

        Message cancelled = Single(Address123);
        Assert.Contains("peruttiin", cancelled.Subject, StringComparison.Ordinal);
        Assert.Contains("PC-4", cancelled.Body, StringComparison.Ordinal);
        Assert.Contains("Turnaus", cancelled.Body, StringComparison.Ordinal);
        Assert.Contains("10.00–11.00", cancelled.Body, StringComparison.Ordinal);
        Assert.Equal("Game room: new event Turnaus", Single(Address456).Subject);
        Assert.Equal(2, Factory.Mail.Messages.Count);
        Assert.DoesNotContain(Factory.Mail.Messages, m => m.Bcc.Contains(Address789) || m.Bcc.Contains(Address900));
    }

    /// <summary>Kriteeri 2.</summary>
    [Fact]
    [Criterion(2)]
    public async Task Tapahtuma_Piilokopioina_EiOsoitteitaSisallossa()
    {
        // spec 011 kriteeri 2
        await Factory.ChangeAsync(async db => (await db.Users.SingleAsync(u => u.Id == Factory.User456)).SetLanguage(Language.Finnish));

        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));

        Message message = Only();
        Assert.Equal([Address123, Address456], message.Bcc.Order(StringComparer.Ordinal));
        Assert.All(Factory.Mail.Messages, m => Privacy.AssertClean(m.Subject + "\n" + m.Body));
    }

    /// <summary>Kriteeri 3.</summary>
    [Fact]
    [Criterion(3)]
    public async Task TapahtumaPeruttu_IlmoitusOmallaKielella()
    {
        // spec 011 kriteeri 3
        Guid roomEvent = (await ApiClient.Json(await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16)))).GetProperty("id").GetGuid();
        Factory.Mail.Clear();

        Assert.Equal(HttpStatusCode.NoContent, (await Api.Send(HttpMethod.Delete, $"/api/v1/tapahtumat/{roomEvent}", T900)).StatusCode);

        Assert.Equal("Pelihuone: tapahtuma Turnaus peruttu", Single(Address123).Subject);
        Assert.Equal("Game room: event Turnaus cancelled", Single(Address456).Subject);
        Assert.Equal(2, Factory.Mail.Messages.Count);
    }

    /// <summary>Kriteeri 4.</summary>
    [Fact]
    [Criterion(4)]
    public async Task VarausPeruttu_VainAdmininPerumastaIlmoitus()
    {
        // spec 011 kriteeri 4
        Guid byAdmin = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));
        Guid own = await BookIdAsync(T123, "PC-5", Times.Monday(12), Times.Monday(13));

        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{byAdmin}", T900);
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{own}", T123);

        Message message = Only();
        Assert.Equal([Address123], message.Bcc);
        Assert.Contains("Admin perui varauksesi PC-4", message.Body, StringComparison.Ordinal);
    }

    /// <summary>Kriteeri 5.</summary>
    [Fact]
    [Criterion(5)]
    public async Task Esto_EstettySaaYhdenViestin()
    {
        // spec 011 kriteeri 5
        await BookIdAsync(T456, "PC-4", Times.Tuesday(10), Times.Tuesday(11));

        await Api.Send(HttpMethod.Post, "/api/v1/estot", T900, new
        {
            kayttaja = Factory.User456,
            alku = Times.Iso(Times.Tuesday(0)),
            loppu = Times.Iso(Times.Local(2027, 1, 13, 0)),
            syy = "Sääntörikkomus",
        });

        Message message = Only();
        Assert.Equal([Address456], message.Bcc);
        Assert.Equal("Game room: booking suspended", message.Subject);
        Assert.Contains("Wed 13 Jan 2027 00:00", message.Body, StringComparison.Ordinal);
        Assert.Contains("Sääntörikkomus", message.Body, StringComparison.Ordinal);
        Assert.Contains("PC-4 Tue 12 Jan 2027 10:00–11:00", message.Body, StringComparison.Ordinal);
    }

    /// <summary>Kriteeri 6.</summary>
    [Fact]
    [Criterion(6)]
    public async Task Vikailmoitus_AdminSaaViestin()
    {
        // spec 011 kriteeri 6
        await ReportFaultAsync(T123);

        Message message = Only();
        Assert.Equal([Address900], message.Bcc);
        Assert.Contains("PC-4", message.Subject, StringComparison.Ordinal);
        Assert.Contains("Näppäimistö ei toimi", message.Body, StringComparison.Ordinal);
        Assert.Contains("Pelaaja 123", message.Body, StringComparison.Ordinal);
    }

    /// <summary>Kriteeri 7.</summary>
    [Fact]
    [Criterion(7)]
    public async Task SmtpEiVastaa_TapahtumaSyntyyJaIlmoituksetOdottavat()
    {
        // spec 011 kriteeri 7
        Factory.Mail.Failing = true;

        Assert.Equal(HttpStatusCode.Created, (await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16))).StatusCode);

        JsonElement[] pending = await QueueAsync("odottaa");
        Assert.Equal(2, pending.Length);
        Assert.All(pending, n => Assert.Equal(1, n.GetProperty("yritykset").GetInt32()));
        Assert.Single((await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/tapahtumat?alkaen=2027-01-11", null))).GetProperty("kohteet").EnumerateArray());
    }

    /// <summary>Kriteeri 8.</summary>
    [Fact]
    [Criterion(8)]
    public async Task SmtpPalaa_SeuraavaPyyntoLahettaaOdottaneet()
    {
        // spec 011 kriteeri 8
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Local(2027, 1, 13, 10), Times.Local(2027, 1, 13, 11));
        Factory.Mail.Failing = true;
        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));
        Factory.Mail.Failing = false;

        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{booking}", T900);

        Assert.Equal(3, Factory.Mail.Messages.Sum(m => m.Bcc.Count));
        Assert.Empty(await QueueAsync("odottaa"));
    }

    /// <summary>Kriteeri 9.</summary>
    [Fact]
    [Criterion(9)]
    public async Task Yritysraja_EpaonnistunutVainAdmininUudelleenlahetyksella()
    {
        // spec 011 kriteeri 9
        Factory.Mail.Failing = true;
        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));
        await Api.Send(HttpMethod.Post, "/api/v1/ilmoitukset/laheta", T900);
        await Api.Send(HttpMethod.Post, "/api/v1/ilmoitukset/laheta", T900);
        Assert.Equal(2, (await QueueAsync("epaonnistunut")).Length);

        Factory.Mail.Failing = false;
        await ReportFaultAsync(T123);
        Assert.DoesNotContain(Factory.Mail.Messages, m => m.Subject.Contains("Turnaus", StringComparison.Ordinal));

        HttpResponseMessage resent = await Api.Send(HttpMethod.Post, "/api/v1/ilmoitukset/laheta", T900);
        Assert.Equal(HttpStatusCode.OK, resent.StatusCode);
        Assert.Equal(2, (await ApiClient.Json(resent)).GetProperty("lahetetty").GetInt32());
        Assert.Empty(await QueueAsync("epaonnistunut"));
        Assert.Equal(3, (await QueueAsync("lahetetty")).Length);
    }

    /// <summary>Kriteeri 10.</summary>
    [Fact]
    [Criterion(10)]
    public async Task Piilokopioryhma2_ViisiVastaanottajaa_KolmeViestia()
    {
        // spec 011 kriteeri 10
        await FiveFinnishRecipientsAsync();
        Factory.Settings.NotificationBatchSizeOverride = 2;

        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));

        Assert.Equal([2, 2, 1], Factory.Mail.Messages.Select(m => m.Bcc.Count));
    }

    /// <summary>Kriteeri 11.</summary>
    [Fact]
    [Criterion(11)]
    public async Task Lahetysraja3_ViisiVastaanottajaa_KaksiOdottaa()
    {
        // spec 011 kriteeri 11
        await FiveFinnishRecipientsAsync();
        Factory.Settings.NotificationSendLimitOverride = 3;

        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));

        Assert.Equal(3, Factory.Mail.Messages.Sum(m => m.Bcc.Count));
        Assert.Equal(2, (await QueueAsync("odottaa")).Length);
    }

    /// <summary>Kriteeri 12.</summary>
    [Fact]
    [Criterion(12)]
    public async Task Jono_KentatIlmanOsoitetta_VainAdmin()
    {
        // spec 011 kriteeri 12
        await ReportFaultAsync(T123);

        JsonElement notification = Assert.Single(await QueueAsync(null));

        Assert.Equal("vikailmoitus", notification.GetProperty("laji").GetString());
        Assert.Equal("lahetetty", notification.GetProperty("tila").GetString());
        Assert.Equal(1, notification.GetProperty("yritykset").GetInt32());
        Assert.Equal("2027-01-11T06:00:00Z", notification.GetProperty("luotu").GetString());
        Assert.Equal("Admin 900", notification.GetProperty("vastaanottaja").GetString());
        await ApiClient.AssertError(await Api.Send(HttpMethod.Get, "/api/v1/ilmoitukset", T123), HttpStatusCode.Forbidden, "ei-oikeutta");
    }

    /// <summary>Kriteeri 13.</summary>
    [Fact]
    [Criterion(13)]
    public async Task TapahtumailmoituksetPois_PerumisilmoitusTuleeSilti()
    {
        // spec 011 kriteeri 13
        HttpResponseMessage set = await Api.Send(HttpMethod.Put, "/api/v1/oma/ilmoitukset", T123, new { tapahtumat = false });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.False((await ApiClient.Json(set)).GetProperty("tapahtumailmoitukset").GetBoolean());
        await BookIdAsync(T123, "PC-4", Times.Tuesday(10), Times.Tuesday(11));

        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));
        Assert.Contains("peruttiin", Single(Address123).Subject, StringComparison.Ordinal);

        Factory.Mail.Clear();
        await Api.Send(HttpMethod.Post, "/api/v1/tapahtumat", T900, new { nimi = "Toinen", kuvaus = "", alku = Times.Iso(Times.Local(2027, 1, 13, 9)), loppu = Times.Iso(Times.Local(2027, 1, 13, 16)) });
        Assert.DoesNotContain(Factory.Mail.Messages, m => m.Bcc.Contains(Address123));
    }

    /// <summary>Kriteeri 14.</summary>
    [Fact]
    [Criterion(14)]
    public async Task Kieli_Englanti_SeuraavaIlmoitusEnglanniksi()
    {
        // spec 011 kriteeri 14
        Guid booking = await BookIdAsync(T123, "PC-4", Times.Monday(10), Times.Monday(11));

        Assert.Equal(HttpStatusCode.OK, (await Api.Send(HttpMethod.Put, "/api/v1/oma/kieli", T123, new { kieli = "en" })).StatusCode);
        await Api.Send(HttpMethod.Delete, $"/api/v1/varaukset/{booking}", T900);

        Assert.Equal("Game room: your booking was cancelled", Single(Address123).Subject);
        await ApiClient.AssertError(await Api.Send(HttpMethod.Put, "/api/v1/oma/kieli", T123, new { kieli = "sv" }), HttpStatusCode.BadRequest, "virheellinen-pyynto");
    }

    /// <summary>Kriteeri 15.</summary>
    [Fact]
    [Criterion(15)]
    public async Task OmaTili_KieliJaValinta()
    {
        // spec 011 kriteeri 15
        JsonElement own = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/oma", T123));
        JsonElement other = await ApiClient.Json(await Api.Send(HttpMethod.Get, "/api/v1/oma", T456));

        Assert.Equal("fi", own.GetProperty("kieli").GetString());
        Assert.True(own.GetProperty("tapahtumailmoitukset").GetBoolean());
        Assert.Equal("en", other.GetProperty("kieli").GetString());
    }

    /// <summary>Kriteeri 16.</summary>
    [Fact]
    [Criterion(16)]
    public async Task Kirjautumiskoodi_LahteeHetiEiJonoon()
    {
        // spec 011 kriteeri 16
        HttpResponseMessage requested = await Api.Send(HttpMethod.Post, "/api/v1/kirjautuminen/koodi", null, new { sahkoposti = "uusi.opiskelija@edu.xamk.fi" });

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Single(Factory.Mail.Sent);
        Assert.Empty(await QueueAsync(null));
    }

    /// <summary>Kriteeri 17.</summary>
    [Fact]
    [Criterion(17)]
    public async Task Vastaukset_Lokit_EiSahkopostiaKoodiaEikaTiivistetta()
    {
        // spec 011 kriteeri 17
        await BookIdAsync(T123, "PC-4", Times.Tuesday(10), Times.Tuesday(11));
        await Api.Organize(T900, Times.Tuesday(9), Times.Tuesday(16));
        await ReportFaultAsync(T123);
        await QueueAsync(null);
        await Api.Send(HttpMethod.Put, "/api/v1/oma/kieli", T123, new { kieli = "en" });

        AssertAllResponsesClean();
        string[] addresses = [Address123, Address456, Address789, Address900];
        Assert.All(Factory.Logs.Lines, line => Assert.DoesNotContain(addresses, address => line.Contains(address, StringComparison.OrdinalIgnoreCase)));
    }

    private Message Only()
    {
        (IReadOnlyList<string> bcc, string subject, string body) = Assert.Single(Factory.Mail.Messages);
        return new Message(bcc, subject, body);
    }

    private Message Single(string address)
    {
        (IReadOnlyList<string> bcc, string subject, string body) = Assert.Single(Factory.Mail.Messages, m => m.Bcc.Contains(address));
        return new Message(bcc, subject, body);
    }

    private async Task FiveFinnishRecipientsAsync()
    {
        await Api.Send(HttpMethod.Put, "/api/v1/oma/kieli", T456, new { kieli = "fi" });
        for (int i = 1; i <= 3; i++)
        {
            await Factory.AddUserAsync($"lisa{i}@example.test", Role.Student, $"Lisä {i}", $"testi-istunto-lisa{i}");
        }
    }

    private Task<HttpResponseMessage> ReportFaultAsync(string token) =>
        Api.Send(HttpMethod.Post, "/api/v1/vikailmoitukset", token, new { pelipiste = "PC-4", kuvaus = "Näppäimistö ei toimi" });

    private async Task<JsonElement[]> QueueAsync(string? status)
    {
        HttpResponseMessage response = await Api.Send(HttpMethod.Get, status is null ? "/api/v1/ilmoitukset" : $"/api/v1/ilmoitukset?tila={status}", T900);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ApiClient.Json(response)).GetProperty("kohteet").EnumerateArray().ToArray();
    }

    private sealed record Message(IReadOnlyList<string> Bcc, string Subject, string Body);
}
