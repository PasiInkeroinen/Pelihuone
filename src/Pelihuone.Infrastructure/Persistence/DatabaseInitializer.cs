using Microsoft.EntityFrameworkCore;
using Pelihuone.Domain.Rooms;
using Pelihuone.Domain.Shared;
using Pelihuone.Domain.Users;
using System.Globalization;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Ajaa migraatiot ja luo pelihuoneen, pelipisteet ja ensimmäiset adminit konfiguraatiosta, jos niitä ei vielä ole.
/// Olemassa olevaa ei muuteta: asetukset vaihdetaan sen jälkeen API:n kautta.
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Alustaa tietokannan.
    /// </summary>
    /// <param name="db">Konteksti.</param>
    /// <param name="setup">Alkuasetukset.</param>
    /// <param name="clock">Kello.</param>
    /// <param name="cancellationToken">Peruutus.</param>
    /// <returns>Tehtävä, joka valmistuu, kun tietokanta on valmis.</returns>
    /// <exception cref="InvalidOperationException">Konfiguraatio rikkoo sääntöä (esim. sääntö 5); ohjelma ei käynnisty.</exception>
    public static async Task InitializeAsync(PelihuoneDbContext db, RoomSetup setup, IClock clock, CancellationToken cancellationToken)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.Rooms.AnyAsync(cancellationToken))
        {
            db.Rooms.Add(CreateRoom(setup));
        }

        foreach (KeyValuePair<string, Platform> station in setup.Stations)
        {
            if (!await db.Stations.AnyAsync(s => s.Code == station.Key, cancellationToken))
            {
                db.Stations.Add(Valid(GamingStation.Create(station.Key, station.Value, null), $"pelipiste {station.Key}"));
            }
        }

        foreach (string address in setup.InitialAdmins)
        {
            Email email = Valid(Email.Create(address), "ensimmäisen adminin osoite");
            User? existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
            if (existing is null)
            {
                db.Users.Add(Valid(User.Create(email, Role.Admin, clock.Now()), "ensimmäinen admin"));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static GameRoom CreateRoom(RoomSetup setup)
    {
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> days = new();
        foreach (KeyValuePair<DayOfWeek, string> day in setup.OpeningHours)
        {
            string[] hours = day.Value.Split('-');
            days[day.Key] = (
                TimeOnly.ParseExact(hours[0].Trim(), "HH:mm", CultureInfo.InvariantCulture),
                TimeOnly.ParseExact(hours[1].Trim(), "HH:mm", CultureInfo.InvariantCulture));
        }

        OpeningHours openingHours = Valid(OpeningHours.Create(days), "aukioloajat");
        BookingPolicy policy = Valid(
            BookingPolicy.Create(
                TimeSpan.FromMinutes(setup.TimeUnitMinutes),
                TimeSpan.FromMinutes(setup.MinimumDurationMinutes),
                TimeSpan.FromMinutes(setup.MaximumDurationMinutes),
                TimeSpan.FromMinutes(setup.DailyQuotaMinutes),
                TimeSpan.FromDays(setup.BookingHorizonDays)),
            "varausasetukset");
        return Valid(GameRoom.Create(setup.Name, setup.TimeZoneId, openingHours, policy), "pelihuone");
    }

    private static T Valid<T>(Result<T> result, string what) =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException($"Konfiguraatio ei kelpaa ({what}): {result.Violation.Message}");
}
