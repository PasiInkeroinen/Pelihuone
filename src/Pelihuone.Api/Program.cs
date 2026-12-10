using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pelihuone.Api.Auth;
using Pelihuone.Api.Contracts;
using Pelihuone.Api.Errors;
using Pelihuone.Application.Access;
using Pelihuone.Application.Auth;
using Pelihuone.Application.Availability;
using Pelihuone.Application.Bookings;
using Pelihuone.Application.Content;
using Pelihuone.Application.Events;
using Pelihuone.Application.Notifications;
using Pelihuone.Application.Rooms;
using Pelihuone.Application.Settings;
using Pelihuone.Application.Shared;
using Pelihuone.Application.Statistics;
using Pelihuone.Domain.Ports;
using Pelihuone.Domain.Shared;
using Pelihuone.Infrastructure.Auth;
using Pelihuone.Infrastructure.Persistence;
using Pelihuone.Infrastructure.Persistence.Repositories;
using System.Text.Json.Serialization;

// Composition root (arkkitehtuuri.md, Suunta): API kokoaa Infrastructuren tässä, muualla se ei viittaa siihen.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(ErrorResponse.Invalid("Pyynnön runko ei ole kelvollista JSONia.")));
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services
    .AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

// Tallennus elää pyynnön ajan (scoped); kello on yksi koko prosessille (arkkitehtuuri.md, Elinkaari).
builder.Services.AddDbContext<PelihuoneDbContext>((services, options) =>
    options.UseSqlite(services.GetRequiredService<IConfiguration>().GetConnectionString("Pelihuone")));
builder.Services.AddScoped<IBookingRepository, EfBookingRepository>();
builder.Services.AddScoped<IRoomRepository, EfRoomRepository>();
builder.Services.AddScoped<IRoomEventRepository, EfRoomEventRepository>();
builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddScoped<ISessionRepository, EfSessionRepository>();
builder.Services.AddScoped<ISuspensionRepository, EfSuspensionRepository>();
builder.Services.AddScoped<ILoginCodeRepository, EfLoginCodeRepository>();
builder.Services.AddScoped<ICatalogRepository, EfCatalogRepository>();
builder.Services.AddScoped<INotificationRepository, EfNotificationRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddSingleton<IClock, Pelihuone.Infrastructure.Time.SystemClock>();
builder.Services.AddSingleton<ICodeHasher>(services =>
    new Sha256CodeHasher(services.GetRequiredService<IConfiguration>()["Pelihuone:HashSalt"] ?? string.Empty));
builder.Services.AddSingleton<ISystemSettings>(services =>
{
    IConfiguration configuration = services.GetRequiredService<IConfiguration>();
    return new ConfiguredSystemSettings
    {
        AllowedDomains = configuration.GetSection("Pelihuone:AllowedDomains").Get<string[]>() ?? [],
        LoginCodeValidity = TimeSpan.FromMinutes(configuration.GetValue<int>("Pelihuone:LoginCodeValidityMinutes")),
        LoginCodeRequestLimit = configuration.GetValue<int>("Pelihuone:LoginCodeRequestLimit"),
        LoginCodeRequestWindow = TimeSpan.FromMinutes(configuration.GetValue<int>("Pelihuone:LoginCodeRequestWindowMinutes")),
        LoginCodeMaxAttempts = configuration.GetValue<int>("Pelihuone:LoginCodeMaxAttempts"),
        SessionExpiry = TimeSpan.FromHours(configuration.GetValue<int>("Pelihuone:SessionExpiryHours")),
        NotificationMaxAttempts = configuration.GetValue<int>("Pelihuone:Ilmoitukset:MaxAttempts"),
        NotificationBatchSize = configuration.GetValue<int>("Pelihuone:Ilmoitukset:BatchSize"),
        NotificationSendLimit = configuration.GetValue<int>("Pelihuone:Ilmoitukset:SendLimit"),
        UsagePeriodMaxDays = configuration.GetValue<int>("Pelihuone:UsagePeriodMaxDays"),
        ImageMaxBytes = configuration.GetValue<long>("Pelihuone:Kuvat:MaxBytes"),
        RoomPhotosMax = configuration.GetValue<int>("Pelihuone:Kuvat:RoomPhotosMax"),
    };
});
builder.Services.AddSingleton<IEmailSender>(services =>
    new SmtpEmailSender(services.GetRequiredService<IConfiguration>().GetSection("Pelihuone:Smtp").Get<SmtpSettings>() ?? new SmtpSettings()));

// Testikäyttäjät vain kehitysympäristössä (ADR 0009, spec 015): muualla lista on tyhjä, vaikka konfiguraatiossa olisi testikäyttäjiä.
TestAccounts testAccounts = builder.Environment.IsDevelopment()
    ? new TestAccounts(builder.Configuration.GetSection("Pelihuone:Kehitys:Testikayttajat").GetChildren().Select(ReadTestAccount).ToList())
    : TestAccounts.None;
builder.Services.AddSingleton(testAccounts);
builder.Services.AddScoped<ListTestAccounts>();
builder.Services.AddScoped<SignInAsTestAccount>();

builder.Services.AddScoped<AuthenticateSession>();
builder.Services.AddScoped<RequestLoginCode>();
builder.Services.AddScoped<LoginWithCode>();
builder.Services.AddScoped<Logout>();
builder.Services.AddScoped<GetOwnAccount>();
builder.Services.AddScoped<SetDisplayName>();
builder.Services.AddScoped<SetLanguage>();
builder.Services.AddScoped<SetNotificationPreference>();
builder.Services.AddScoped<AcceptGuidelines>();
builder.Services.AddScoped<BookStation>();
builder.Services.AddScoped<CancelBooking>();
builder.Services.AddScoped<EndBookingEarly>();
builder.Services.AddScoped<FindUsers>();
builder.Services.AddScoped<ListSuspensions>();
builder.Services.AddScoped<UpdateGame>();
builder.Services.AddScoped<RemoveGame>();
builder.Services.AddScoped<RemoveNews>();
builder.Services.AddScoped<NotificationOutbox>();
builder.Services.AddScoped<SendPendingNotifications>();
builder.Services.AddScoped<ListNotifications>();
builder.Services.AddScoped<GetUsage>();
builder.Services.AddScoped<UploadImage>();
builder.Services.AddScoped<RemoveImage>();
builder.Services.AddScoped<ListImages>();
builder.Services.AddScoped<GetImage>();
builder.Services.AddScoped<GetBooking>();
builder.Services.AddScoped<GetAvailabilityNow>();
builder.Services.AddScoped<GetAvailabilityForDay>();
builder.Services.AddScoped<GetUsedTime>();
builder.Services.AddScoped<OrganizeRoomEvent>();
builder.Services.AddScoped<CancelRoomEvent>();
builder.Services.AddScoped<ListRoomEvents>();
builder.Services.AddScoped<GetRoomEvent>();
builder.Services.AddScoped<MoveBooking>();
builder.Services.AddScoped<ExtendBooking>();
builder.Services.AddScoped<ListOwnBookings>();
builder.Services.AddScoped<ListStations>();
builder.Services.AddScoped<AddStation>();
builder.Services.AddScoped<SetStationStatus>();
builder.Services.AddScoped<MoveStation>();
builder.Services.AddScoped<RemoveStation>();
builder.Services.AddScoped<GetSettings>();
builder.Services.AddScoped<SetOpeningHours>();
builder.Services.AddScoped<SetOpeningException>();
builder.Services.AddScoped<RemoveOpeningException>();
builder.Services.AddScoped<SetBookingPolicy>();
builder.Services.AddScoped<AssignRole>();
builder.Services.AddScoped<Suspend>();
builder.Services.AddScoped<LiftSuspension>();
builder.Services.AddScoped<GetGuidelines>();
builder.Services.AddScoped<UpdateGuidelines>();
builder.Services.AddScoped<ListGames>();
builder.Services.AddScoped<AddGame>();
builder.Services.AddScoped<RequestGame>();
builder.Services.AddScoped<ListGameRequests>();
builder.Services.AddScoped<ReportFault>();
builder.Services.AddScoped<ListFaultReports>();
builder.Services.AddScoped<PublishNews>();
builder.Services.AddScoped<ListNews>();

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    RoomSetup setup = app.Configuration.GetSection("Pelihuone:Huone").Get<RoomSetup>()
        ?? throw new InvalidOperationException("Konfiguraatiosta puuttuu osio Pelihuone:Huone.");
    await DatabaseInitializer.InitializeAsync(
        scope.ServiceProvider.GetRequiredService<PelihuoneDbContext>(),
        setup,
        scope.ServiceProvider.GetRequiredService<IClock>(),
        CancellationToken.None);
}

if (testAccounts.Enabled)
{
    app.Logger.LogWarning(
        "Testikäyttäjät ovat käytössä ({Tunnukset}): kirjautuminen ilman koodia. Vain kehitysympäristöön (ADR 0009).",
        string.Join(", ", testAccounts.All.Select(a => a.Key)));
}

app.UseExceptionHandler();

// Turvaotsakkeet jokaiseen vastaukseen (ADR 0006): käyttöliittymän skriptit, tyylit, kuvat ja kutsut vain omasta osoitteesta,
// eikä sivua saa kehystää. Reactin tyyliattribuutit asetetaan DOM:n kautta, joten 'unsafe-inline' ei ole tarpeen.
const string ContentSecurityPolicy =
    "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; "
    + "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
app.Use(async (context, next) =>
{
    IHeaderDictionary headers = context.Response.Headers;
    headers.ContentSecurityPolicy = ContentSecurityPolicy;
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    await next(context);
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Käännetty käyttöliittymä jaetaan kansiosta wwwroot/ samasta osoitteesta kuin rajapinta (ADR 0006, spec 010 tehtävä 6).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Tuntematon /api-polku on rajapinnan 404 samassa muodossa kuin muut virheet, ei käyttöliittymän sivu.
app.MapFallback("/api/{**polku}", () => Results.Json(
    ErrorResponse.From(new RuleViolation(RuleCodes.NotFound, "Rajapinnassa ei ole tätä reittiä.")),
    statusCode: StatusCodes.Status404NotFound));

// Muut polut ovat käyttöliittymän reittejä (/paiva/2027-01-11, /admin …), joten selain saa index.html:n ja React Router näyttää näkymän.
app.MapFallbackToFile("index.html");

await app.RunAsync();

// Lukee testikäyttäjän konfiguraatiosta; puutteellinen määrittely kaatuu käynnistyksessä eikä vasta kirjautuessa.
static TestAccount ReadTestAccount(IConfigurationSection section)
{
    string key = section["Tunnus"] ?? throw new InvalidOperationException($"Testikäyttäjältä {section.Path} puuttuu Tunnus.");
    string displayName = section["Nayttonimi"] ?? throw new InvalidOperationException($"Testikäyttäjältä {section.Path} puuttuu Nayttonimi.");
    if (!Wire.TryParseRole(section["Rooli"], out Pelihuone.Domain.Users.Role role) || role == Pelihuone.Domain.Users.Role.Visitor)
    {
        throw new InvalidOperationException($"Testikäyttäjän {section.Path} rooli on opiskelija tai admin.");
    }

    return new TestAccount(key, displayName, role);
}

/// <summary>
/// Sovelluksen käynnistys. Julkinen, jotta <c>Pelihuone.Api.Tests</c> voi käynnistää sen <c>WebApplicationFactory</c>-isännässä.
/// </summary>
public partial class Program;
