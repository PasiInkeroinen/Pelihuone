namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö julkaista tiedote.
/// </summary>
/// <param name="Title">Otsikko.</param>
/// <param name="Body">Teksti.</param>
public sealed record PublishNewsCommand(string Title, string Body);
