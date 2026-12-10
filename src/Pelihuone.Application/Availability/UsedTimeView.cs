namespace Pelihuone.Application.Availability;

/// <summary>
/// Käyttäjän käytetty aika ja päiväkiintiö (rajapinta.md, Käytetty aika).
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Used">Käytetty aika aikavälien unionina.</param>
/// <param name="Quota">Päiväkiintiö.</param>
/// <param name="Remaining">Jäljellä oleva aika, vähintään nolla.</param>
public sealed record UsedTimeView(DateOnly Day, TimeSpan Used, TimeSpan Quota, TimeSpan Remaining);
