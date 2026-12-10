using Pelihuone.Domain.Catalog;

namespace Pelihuone.Application.Content;

/// <summary>
/// Tiedote.
/// </summary>
/// <param name="Id">Tunniste.</param>
/// <param name="Title">Otsikko.</param>
/// <param name="Body">Teksti.</param>
/// <param name="PublishedAt">Julkaisuhetki.</param>
public sealed record NewsView(Guid Id, string Title, string Body, DateTimeOffset PublishedAt)
{
    /// <summary>
    /// Muodostaa näkymän.
    /// </summary>
    /// <param name="post">Tiedote.</param>
    /// <returns>Näkymä.</returns>
    public static NewsView From(NewsPost post) => new(post.Id, post.Title, post.Body, post.PublishedAt);
}
