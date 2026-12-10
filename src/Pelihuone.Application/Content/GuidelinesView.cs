using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Huoneen säännöt ja tiedot tilasta.
/// </summary>
/// <param name="Version">Versio.</param>
/// <param name="Text">Säännöt.</param>
/// <param name="Location">Sijainti.</param>
/// <param name="DiscordLink">Discord-linkki tai <c>null</c>.</param>
/// <param name="PublishedAt">Julkaisuhetki.</param>
public sealed record GuidelinesView(int Version, string Text, string Location, Uri? DiscordLink, DateTimeOffset PublishedAt)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="guidelines">Säännöt.</param>
    /// <returns>Näkymä.</returns>
    public static GuidelinesView From(RoomGuidelines guidelines) =>
        new(guidelines.Version, guidelines.Text, guidelines.Location, guidelines.DiscordLink, guidelines.PublishedAt);
}
