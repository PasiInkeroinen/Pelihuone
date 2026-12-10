namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö hakea kuvan tavut.
/// </summary>
/// <param name="ImageId">Kuvan tunniste.</param>
public sealed record GetImageQuery(Guid ImageId);
