namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö julkaista huoneen säännöistä uusi versio.
/// </summary>
/// <param name="Text">Säännöt.</param>
/// <param name="Location">Sijainti tai <c>null</c>.</param>
/// <param name="DiscordLink">Discord-osoite tai <c>null</c>.</param>
public sealed record UpdateGuidelinesCommand(string Text, string? Location, string? DiscordLink);
