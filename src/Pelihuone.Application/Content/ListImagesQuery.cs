using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Pyyntö listata kuvat.
/// </summary>
/// <param name="Kind">Laji tai <c>null</c> kaikille.</param>
public sealed record ListImagesQuery(ImageKind? Kind);
