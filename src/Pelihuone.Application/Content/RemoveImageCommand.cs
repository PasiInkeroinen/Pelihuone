namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö poistaa kuva.
/// </summary>
/// <param name="ImageId">Kuvan tunniste.</param>
public sealed record RemoveImageCommand(Guid ImageId);
