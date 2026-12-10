using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;
using Pelihuone.Infrastructure.Persistence;
using System.Collections.Concurrent;

namespace Pelihuone.Api.Tests;

/// <summary>
/// API-isäntä SQLitella tilapäistiedostossa ja kiinteällä kellolla. Konfiguraatio on <c>appsettings.json</c>:n oletukset;
/// testi lisää vain yhteyden ja suolan. Specin lähtötila palautetaan ennen jokaista kriteeriä (<see cref="ResetAsync"/>).
/// </summary>
public sealed class PelihuoneApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"pelihuone-test-{Guid.NewGuid():N}.db");

    /// <summary>Kiinteä kello.</summary>
    public TestClock Clock { get; } = new();

    /// <summary>Kaikkien vastausten rungot tietosuojatestiä varten.</summary>
    public ConcurrentQueue<string> ResponseBodies { get; } = new();

    /// <summary>Lähetetyt kirjautumiskoodit (SMTP:n tilalla).</summary>
    public RecordingEmailSender Mail { get; } = new();

    /// <summary>Asetukset, joita kriteeri voi vaihtaa ajon aikana.</summary>
    public TestSystemSettings Settings { get; } = new();

    /// <summary>Kaikki lokirivit.</summary>
    public LogCapture Logs { get; } = new();

    /// <summary>Konfiguraation ensimmäinen admin (spec 005 kriteeri 14).</summary>
    public string InitialAdminEmail => "eka.admin@xamk.fi";

    /// <summary>Opiskelija 123.</summary>
    public Guid User123 { get; private set; }

    /// <summary>Opiskelija 456.</summary>
    public Guid User456 { get; private set; }

    /// <summary>Admin 900.</summary>
    public Guid Admin900 { get; private set; }

    /// <summary>Käyttäjän 123 istuntotunniste.</summary>
    public string Token123 => "testi-istunto-123";

    /// <summary>Käyttäjän 456 istuntotunniste.</summary>
    public string Token456 => "testi-istunto-456";

    /// <summary>Adminin 900 istuntotunniste.</summary>
    public string Token900 => "testi-istunto-900";

    /// <summary>
    /// Luo asiakkaan, joka tallentaa vastausten rungot.
    /// </summary>
    /// <returns>HTTP-asiakas.</returns>
    public HttpClient CreateRecordingClient() => CreateDefaultClient(new RecordingHandler(ResponseBodies));

    /// <summary>
    /// Palauttaa spec 001:n lähtötilan: ei varauksia, tapahtumia eikä estoja; käyttäjät 123, 456 ja 900 näyttöniminen,
    /// säännöt versio 1 hyväksytty, istunnot voimassa; kello ma 11.1.2027 klo 8.00; poikkeuspäivä 15.1.2027 suljettu.
    /// </summary>
    /// <returns>Tehtävä.</returns>
    public async Task ResetAsync()
    {
        Clock.Set(Times.Monday(8));
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        PelihuoneDbContext db = scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>();

        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS \"TestiTallennusEpaonnistuu\";");
        await db.Bookings.ExecuteDeleteAsync();
        await db.RoomEvents.ExecuteDeleteAsync();
        await db.Suspensions.ExecuteDeleteAsync();
        await db.Sessions.ExecuteDeleteAsync();
        await db.LoginCodes.ExecuteDeleteAsync();
        await db.Users.ExecuteDeleteAsync();
        Mail.Clear();
        Settings.Reset();
        await db.Notifications.ExecuteDeleteAsync();

        // Kuvien tavut poistuvat kaskadilla (ADR 0008).
        await db.RoomImages.ExecuteDeleteAsync();
        await db.Guidelines.ExecuteDeleteAsync();
        await db.Games.ExecuteDeleteAsync();
        await db.GameRequests.ExecuteDeleteAsync();
        await db.FaultReports.ExecuteDeleteAsync();
        await db.NewsPosts.ExecuteDeleteAsync();

        // Testin oikotie: poistettukin piste palautetaan (Domain ei salli sitä), ja testien lisäämät pisteet poistetaan.
        string[] configured = ["PC-1", "PC-2", "PC-3", "PC-4", "PC-5", "PC-6", "PS5", "SWITCH"];
        await db.Stations.Where(s => !configured.Contains(s.Code)).ExecuteDeleteAsync();
        await db.Stations.ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, StationStatus.InUse).SetProperty(x => x.Position, (Position?)null));

        GameRoom room = await db.Rooms.SingleAsync();
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> weekdays = new();
        foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            weekdays[day] = (new TimeOnly(7, 0), new TimeOnly(16, 0));
        }

        room.ChangeOpeningHours(OpeningHours.Create(weekdays).Value);
        room.ChangePolicy(BookingPolicy.Create(
            TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromHours(4), TimeSpan.FromHours(4), TimeSpan.FromDays(60)).Value);
        foreach (OpeningException exception in room.OpeningExceptions.ToList())
        {
            room.RemoveOpeningException(exception.Day);
        }

        room.SetOpeningException(OpeningException.Create(new DateOnly(2027, 1, 15), null, null).Value);
        db.Guidelines.Add(RoomGuidelines.Create("Siivoa jälkesi ja kirjaa vika.", "Kampus, huone A123", new Uri("https://discord.gg/pelihuone-testi"), Clock.Now()).Value);
        await db.SaveChangesAsync();

        User123 = await AddUserAsync("opiskelija123@example.test", Role.Student, "Pelaaja 123", Token123);
        User456 = await AddUserAsync("opiskelija456@example.test", Role.Student, "Pelaaja 456", Token456);
        Admin900 = await AddUserAsync("admin900@example.test", Role.Admin, "Admin 900", Token900);
    }

    /// <summary>
    /// Lisää käyttäjän ja hänelle istunnon suoraan tietokantaan (kirjautuminen on spec 005).
    /// </summary>
    /// <param name="email">Osoite.</param>
    /// <param name="role">Rooli.</param>
    /// <param name="displayName">Näyttönimi tai <c>null</c>.</param>
    /// <param name="token">Istuntotunniste.</param>
    /// <param name="acceptGuidelines">Hyväksyykö käyttäjä säännöt versio 1.</param>
    /// <returns>Käyttäjän tunniste.</returns>
    public async Task<Guid> AddUserAsync(string email, Role role, string? displayName, string token, bool acceptGuidelines = true)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        PelihuoneDbContext db = scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>();
        ICodeHasher hasher = scope.ServiceProvider.GetRequiredService<ICodeHasher>();

        User user = User.Create(Email.Create(email).Value, role, Clock.Now()).Value;
        if (displayName is not null)
        {
            user.SetDisplayName(displayName);
        }

        if (acceptGuidelines)
        {
            user.AcceptGuidelines(1);
        }

        db.Users.Add(user);
        db.Sessions.Add(DeviceSession.Create(user.Id, hasher.Hash(token), Clock.Now()).Value);
        await db.SaveChangesAsync();
        return user.Id;
    }

    /// <summary>
    /// Siirtää kellon ja uusii istunnot, jotta kriteeri voi tapahtua toisena päivänä ilman, että istunto vanhenee.
    /// </summary>
    /// <param name="now">Uusi hetki.</param>
    /// <returns>Tehtävä.</returns>
    public async Task MoveClockAsync(DateTimeOffset now)
    {
        Clock.Set(now);
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        PelihuoneDbContext db = scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>();
        foreach (DeviceSession session in await db.Sessions.ToListAsync())
        {
            // Testin oikotie: istunto merkitään käytetyksi uudella hetkellä, kuin käyttäjä olisi kirjautunut uudelleen.
            db.Entry(session).Property(s => s.LastUsedAt).CurrentValue = now;
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Ajaa käynnistyksen alustuksen uudelleen (ensimmäiset adminit konfiguraatiosta), koska <see cref="ResetAsync"/> poistaa käyttäjät.
    /// </summary>
    /// <returns>Tehtävä.</returns>
    public async Task ReinitializeAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        RoomSetup setup = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("Pelihuone:Huone").Get<RoomSetup>()!;
        await DatabaseInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>(), setup, Clock, CancellationToken.None);
    }

    /// <summary>
    /// Ajaa toimenpiteen tietokantaa vasten omassa yksikössään (esim. aseta piste huoltoon, lisää esto).
    /// </summary>
    /// <param name="change">Muutos.</param>
    /// <returns>Tehtävä.</returns>
    public async Task ChangeAsync(Func<PelihuoneDbContext, Task> change)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        PelihuoneDbContext db = scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>();
        await change(db);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Lukee tietokannasta omassa yksikössään.
    /// </summary>
    /// <typeparam name="T">Tuloksen tyyppi.</typeparam>
    /// <param name="read">Luku.</param>
    /// <returns>Tulos.</returns>
    public async Task<T> ReadAsync<T>(Func<PelihuoneDbContext, Task<T>> read)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>());
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Pelihuone", $"Data Source={_databasePath}");
        builder.UseSetting("Pelihuone:HashSalt", "testisuola-ei-salaisuus-0123456789");
        builder.UseSetting("Pelihuone:Huone:InitialAdmins:0", InitialAdminEmail);
        builder.ConfigureLogging(logging =>
        {
            logging.AddProvider(Logs);

            // Kaappaus näkee kaiken Debug-tasolta, vaikka appsettings.json suodattaa muut lokit.
            logging.AddFilter<LogCapture>(null, LogLevel.Debug);
        });
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IClock>(Clock);
            services.AddSingleton<IEmailSender>(Mail);

            // Sovelluksen oma asetusolio kääritään, jotta kriteeri voi vaihtaa arvon ajon aikana (kielto 9).
            ServiceDescriptor configured = services.Single(d => d.ServiceType == typeof(ISystemSettings));
            services.Remove(configured);
            services.AddSingleton<ISystemSettings>(provider => Settings.Wrap((ISystemSettings)configured.ImplementationFactory!(provider)));
        });
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
