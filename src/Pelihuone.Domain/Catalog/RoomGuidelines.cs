using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Huoneen säännöt ja tiedot tilasta: käyttöohjeet, sijainti ja Discord-linkki. Jokainen muutos on uusi versio,
/// jonka käyttäjä hyväksyy ennen varaamista (sääntö 24).
/// </summary>
public sealed class RoomGuidelines
{
    private RoomGuidelines(int version, string text, string location, Uri? discordLink, DateTimeOffset publishedAt)
    {
        Version = version;
        Text = text;
        Location = location;
        DiscordLink = discordLink;
        PublishedAt = publishedAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private RoomGuidelines()
    {
        Text = null!;
        Location = null!;
    }

    /// <summary>Versio, alkaa 1:stä.</summary>
    public int Version { get; private set; }

    /// <summary>Säännöt asiakkaan sanoin.</summary>
    public string Text { get; private set; }

    /// <summary>Mistä tila löytyy; voi olla tyhjä.</summary>
    public string Location { get; private set; }

    /// <summary>Discord-kanavan osoite tai <c>null</c>.</summary>
    public Uri? DiscordLink { get; private set; }

    /// <summary>Julkaisuhetki.</summary>
    public DateTimeOffset PublishedAt { get; private set; }

    /// <summary>
    /// Julkaisee ensimmäisen version.
    /// </summary>
    /// <param name="text">Säännöt, ei tyhjä.</param>
    /// <param name="location">Sijainti; <c>null</c> on tyhjä.</param>
    /// <param name="discordLink">Discord-osoite tai <c>null</c>; vain https.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Säännöt tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<RoomGuidelines> Create(string text, string? location, Uri? discordLink, DateTimeOffset now) =>
        Build(1, text, location, discordLink, now);

    /// <summary>
    /// Julkaisee seuraavan version. Käyttäjien pitää hyväksyä se ennen seuraavaa varausta (sääntö 24).
    /// </summary>
    /// <param name="text">Säännöt, ei tyhjä.</param>
    /// <param name="location">Sijainti; <c>null</c> on tyhjä.</param>
    /// <param name="discordLink">Discord-osoite tai <c>null</c>; vain https.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Uusi versio tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public Result<RoomGuidelines> Revise(string text, string? location, Uri? discordLink, DateTimeOffset now) =>
        Build(Version + 1, text, location, discordLink, now);

    private static Result<RoomGuidelines> Build(int version, string text, string? location, Uri? discordLink, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Result<RoomGuidelines>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Säännöt eivät voi olla tyhjät."));
        }

        if (discordLink is not null && (!discordLink.IsAbsoluteUri || discordLink.Scheme != Uri.UriSchemeHttps))
        {
            return Result<RoomGuidelines>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Discord-linkin pitää olla https-osoite."));
        }

        return Result<RoomGuidelines>.Ok(new RoomGuidelines(version, text.Trim(), location?.Trim() ?? string.Empty, discordLink, now));
    }
}
