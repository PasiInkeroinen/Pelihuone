using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Bookings;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Events;
using Pelihuone.Domain.Notifications;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Users;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Tallennuksen toteutus EF Corella ja SQLitella. Elää yhden pyynnön ajan (scoped, arkkitehtuuri.md, Elinkaari).
/// Domain ei tiedä tästä mitään (kielto 3).
/// </summary>
public sealed class PelihuoneDbContext : DbContext
{
    /// <summary>
    /// Luo kontekstin.
    /// </summary>
    /// <param name="options">Asetukset, mm. SQLite-yhteys.</param>
    public PelihuoneDbContext(DbContextOptions<PelihuoneDbContext> options)
        : base(options)
    {
    }

    /// <summary>Pelihuoneet; tässä versiossa yksi.</summary>
    public DbSet<GameRoom> Rooms => Set<GameRoom>();

    /// <summary>Pelipisteet.</summary>
    public DbSet<GamingStation> Stations => Set<GamingStation>();

    /// <summary>Varaukset.</summary>
    public DbSet<Booking> Bookings => Set<Booking>();

    /// <summary>Tapahtumat.</summary>
    public DbSet<RoomEvent> RoomEvents => Set<RoomEvent>();

    /// <summary>Käyttäjät.</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Laiteistunnot.</summary>
    public DbSet<DeviceSession> Sessions => Set<DeviceSession>();

    /// <summary>Kirjautumiskoodit (vain tiivisteet).</summary>
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();

    /// <summary>Estot.</summary>
    public DbSet<Suspension> Suspensions => Set<Suspension>();

    /// <summary>Huoneen sääntöjen versiot.</summary>
    public DbSet<RoomGuidelines> Guidelines => Set<RoomGuidelines>();

    /// <summary>Pelit asennuksineen.</summary>
    public DbSet<Game> Games => Set<Game>();

    /// <summary>Pelitoiveet.</summary>
    public DbSet<GameRequest> GameRequests => Set<GameRequest>();

    /// <summary>Vikailmoitukset.</summary>
    public DbSet<FaultReport> FaultReports => Set<FaultReport>();

    /// <summary>Tiedotteet.</summary>
    public DbSet<NewsPost> NewsPosts => Set<NewsPost>();

    /// <summary>Kuvat ilman tavuja (ADR 0008).</summary>
    public DbSet<RoomImage> RoomImages => Set<RoomImage>();

    /// <summary>Kuvien tavut omassa taulussaan, jotta lista ei lataa niitä.</summary>
    public DbSet<RoomImageContent> RoomImageContents => Set<RoomImageContent>();

    /// <summary>Ilmoitusjono (ADR 0007).</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
        configurationBuilder.Properties<TimeSpan>().HaveConversion<long>();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameRoom>(room =>
        {
            room.HasKey(r => r.Id);
            room.Property(r => r.Name).HasMaxLength(100);
            room.Property(r => r.TimeZoneId).HasMaxLength(64);
            room.Property(r => r.OpeningHours).HasConversion(new OpeningHoursConverter()).HasMaxLength(200);
            room.ComplexProperty(r => r.Policy);
            room.OwnsMany(r => r.OpeningExceptions, exception =>
            {
                exception.ToTable("OpeningExceptions");
                exception.WithOwner().HasForeignKey("RoomId");
                exception.Property<int>("Id");
                exception.HasKey("Id");
                exception.HasIndex("RoomId", nameof(OpeningException.Day)).IsUnique();
            });
            room.Navigation(r => r.OpeningExceptions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<GamingStation>(station =>
        {
            station.HasKey(s => s.Code);
            station.Property(s => s.Code).HasMaxLength(20);
            station.Property(s => s.Position).HasConversion(new PositionConverter()).HasMaxLength(20);
        });

        modelBuilder.Entity<Booking>(booking =>
        {
            booking.HasKey(b => b.Id);
            booking.Property(b => b.StationCode).HasMaxLength(20);
            booking.ComplexProperty(b => b.Slot);
            booking.HasIndex(b => b.UserId);
            booking.HasIndex(b => b.StationCode);

            // Uniikki-indeksi (pelipiste, alku) voimassa oleville varauksille on migraatiossa SQL:nä (ADR 0002),
            // koska indeksi kompleksityypin sarakkeeseen ehdolla ei ilmaistu mallissa.
        });

        modelBuilder.Entity<RoomEvent>(roomEvent =>
        {
            roomEvent.HasKey(e => e.Id);
            roomEvent.Property(e => e.Name).HasMaxLength(100);
            roomEvent.Property(e => e.Description).HasMaxLength(2000);
            roomEvent.ComplexProperty(e => e.Slot);
        });

        modelBuilder.Entity<User>(user =>
        {
            user.HasKey(u => u.Id);
            user.Property(u => u.Email).HasConversion(e => e.Value, v => Email.Create(v).Value).HasMaxLength(254);
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.DisplayName).HasMaxLength(40);
        });

        modelBuilder.Entity<DeviceSession>(session =>
        {
            session.HasKey(s => s.Id);
            session.Property(s => s.TokenHash).HasMaxLength(128);
            session.HasIndex(s => s.TokenHash).IsUnique();
        });

        modelBuilder.Entity<LoginCode>(loginCode =>
        {
            loginCode.HasKey(c => c.Id);
            loginCode.Property(c => c.Email).HasConversion(e => e.Value, v => Email.Create(v).Value).HasMaxLength(254);
            loginCode.Property(c => c.CodeHash).HasMaxLength(128);
            loginCode.HasIndex(c => new { c.Email, c.CreatedAt });
        });

        modelBuilder.Entity<Suspension>(suspension =>
        {
            suspension.HasKey(s => s.Id);
            suspension.Property(s => s.Reason).HasMaxLength(500);
            suspension.HasIndex(s => s.UserId);
        });

        modelBuilder.Entity<Game>(game =>
        {
            game.HasKey(g => g.Id);
            game.Property(g => g.Name).HasMaxLength(100);
            game.Property(g => g.Description).HasMaxLength(2000);
            game.OwnsMany(g => g.Installations, installation =>
            {
                installation.ToTable("Installations");
                installation.WithOwner().HasForeignKey("GameId");
                installation.Property<int>("Id");
                installation.HasKey("Id");
                installation.Property(i => i.Service).HasMaxLength(50);
            });
            game.Navigation(g => g.Installations).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<GameRequest>(request =>
        {
            request.HasKey(r => r.Id);
            request.Property(r => r.Title).HasMaxLength(100);
            request.Property(r => r.Reason).HasMaxLength(500);
        });

        modelBuilder.Entity<FaultReport>(report =>
        {
            report.HasKey(r => r.Id);
            report.Property(r => r.StationCode).HasMaxLength(20);
            report.Property(r => r.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<NewsPost>(post =>
        {
            post.HasKey(n => n.Id);
            post.Property(n => n.Title).HasMaxLength(150);
            post.Property(n => n.Body).HasMaxLength(5000);
        });

        modelBuilder.Entity<RoomGuidelines>(guidelines =>
        {
            guidelines.HasKey(g => g.Version);
            guidelines.Property(g => g.Version).ValueGeneratedNever();
            guidelines.Property(g => g.Location).HasMaxLength(500);
        });

        modelBuilder.Entity<RoomImage>(image =>
        {
            image.HasKey(i => i.Id);
            image.Property(i => i.ContentType).HasMaxLength(20);
            image.Property(i => i.Caption).HasMaxLength(200);
        });

        modelBuilder.Entity<RoomImageContent>(content =>
        {
            content.HasKey(c => c.ImageId);
            content.HasOne<RoomImage>().WithOne().HasForeignKey<RoomImageContent>(c => c.ImageId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Notification>(notification =>
        {
            notification.HasKey(n => n.Id);
            notification.Property(n => n.Subject).HasMaxLength(200);
            notification.Property(n => n.Body).HasMaxLength(4000);
            notification.HasIndex(n => new { n.Status, n.CreatedAt });
        });
    }
}
