using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö ladata kuva.
/// </summary>
/// <param name="Kind">Laji.</param>
/// <param name="Data">Tiedoston tavut.</param>
/// <param name="Caption">Kuvateksti tai <c>null</c>.</param>
public sealed record UploadImageCommand(ImageKind Kind, byte[] Data, string? Caption);
