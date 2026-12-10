using Pelihuone.Domain.Rooms;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Pelihuoneen alkuasetukset konfiguraatiosta (<c>appsettings.json</c>, osio <c>Pelihuone</c>). Ei demodataa (arkkitehtuuri.md, Ei-tavoitteet).
/// </summary>
public sealed class RoomSetup
{
    /// <summary>Pelihuoneen nimi.</summary>
    public string Name { get; init; } = "Pelihuone";

    /// <summary>IANA-aikavyöhyke.</summary>
    public string TimeZoneId { get; init; } = string.Empty;

    /// <summary>Aukioloajat viikonpäivittäin, esim. <c>Monday</c> → <c>07:00-16:00</c>. Puuttuva päivä on suljettu.</summary>
    public Dictionary<DayOfWeek, string> OpeningHours { get; init; } = [];

    /// <summary>Aikayksikkö minuutteina.</summary>
    public int TimeUnitMinutes { get; init; }

    /// <summary>Vähimmäiskesto minuutteina.</summary>
    public int MinimumDurationMinutes { get; init; }

    /// <summary>Enimmäiskesto minuutteina.</summary>
    public int MaximumDurationMinutes { get; init; }

    /// <summary>Päiväkiintiö minuutteina.</summary>
    public int DailyQuotaMinutes { get; init; }

    /// <summary>Varaushorisontti päivinä.</summary>
    public int BookingHorizonDays { get; init; }

    /// <summary>Pelipisteet: tunnus → alusta.</summary>
    public Dictionary<string, Platform> Stations { get; init; } = [];

    /// <summary>Ensimmäisten adminien sähköpostiosoitteet (salaisuus, <c>dotnet user-secrets</c>).</summary>
    public List<string> InitialAdmins { get; init; } = [];
}
