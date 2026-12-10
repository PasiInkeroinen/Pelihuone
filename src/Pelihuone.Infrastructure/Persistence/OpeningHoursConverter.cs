using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pelihuone.Domain.Rooms;
using System.Globalization;

namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Tallentaa viikonpäivien aukioloajat yhtenä tekstinä, esim. <c>1=07:00-16:00;2=07:00-16:00</c> (viikonpäivän numero = <see cref="DayOfWeek"/>).
/// </summary>
internal sealed class OpeningHoursConverter : ValueConverter<OpeningHours, string>
{
    /// <summary>
    /// Luo muuntimen.
    /// </summary>
    public OpeningHoursConverter()
        : base(v => Write(v), v => Read(v))
    {
    }

    private static string Write(OpeningHours hours) =>
        string.Join(';', hours.Days
            .OrderBy(d => d.Key)
            .Select(d => string.Create(CultureInfo.InvariantCulture, $"{(int)d.Key}={d.Value.Opens:HH\\:mm}-{d.Value.Closes:HH\\:mm}")));

    private static OpeningHours Read(string value)
    {
        Dictionary<DayOfWeek, (TimeOnly Opens, TimeOnly Closes)> days = new();
        foreach (string part in value.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] dayAndHours = part.Split('=');
            string[] hours = dayAndHours[1].Split('-');
            days[(DayOfWeek)int.Parse(dayAndHours[0], CultureInfo.InvariantCulture)] = (
                TimeOnly.ParseExact(hours[0], "HH:mm", CultureInfo.InvariantCulture),
                TimeOnly.ParseExact(hours[1], "HH:mm", CultureInfo.InvariantCulture));
        }

        // Tallennettu arvo on luotu OpeningHours.Create-metodilla, joten se on kelvollinen.
        return OpeningHours.Create(days).Value;
    }
}
