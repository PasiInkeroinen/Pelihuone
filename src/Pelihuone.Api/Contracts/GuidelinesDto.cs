using Pelihuone.Application.Content;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Huoneen säännöt ja tiedot tilasta (pyyntö ilman versiota, vastaus versioineen).
/// </summary>
/// <param name="Version">Versio; ei pyynnössä.</param>
/// <param name="Text">Säännöt.</param>
/// <param name="Location">Sijainti.</param>
/// <param name="Discord">Discord-linkki.</param>
public sealed record GuidelinesDto(
    [property: JsonPropertyName("versio")] int? Version,
    [property: JsonPropertyName("teksti")] string? Text,
    [property: JsonPropertyName("sijainti")] string? Location,
    [property: JsonPropertyName("discord")] string? Discord)
{
    /// <summary>
    /// Muodostaa vastauksen.
    /// </summary>
    /// <param name="view">Säännöt.</param>
    /// <returns>Vastaus.</returns>
    public static GuidelinesDto From(GuidelinesView view) => new(view.Version, view.Text, view.Location, view.DiscordLink?.ToString());
}
