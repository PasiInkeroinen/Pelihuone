using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Adminin julkaisema tiedote. Ilmoitus tiedotteesta ei lähde (ADR 0004).
/// </summary>
public sealed class NewsPost
{
    private NewsPost(Guid id, string title, string body, Guid authorId, DateTimeOffset publishedAt)
    {
        Id = id;
        Title = title;
        Body = body;
        AuthorId = authorId;
        PublishedAt = publishedAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private NewsPost()
    {
        Title = null!;
        Body = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Otsikko.</summary>
    public string Title { get; private set; }

    /// <summary>Teksti.</summary>
    public string Body { get; private set; }

    /// <summary>Julkaisija (admin).</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>Julkaisuhetki.</summary>
    public DateTimeOffset PublishedAt { get; private set; }

    /// <summary>
    /// Julkaisee tiedotteen.
    /// </summary>
    /// <param name="title">Otsikko, 1–150 merkkiä.</param>
    /// <param name="body">Teksti, 1–5000 merkkiä.</param>
    /// <param name="authorId">Julkaisija.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Tiedote tai sääntövirhe <c>virheellinen-arvo</c>.</returns>
    public static Result<NewsPost> Create(string title, string body, Guid authorId, DateTimeOffset now)
    {
        string trimmedTitle = (title ?? string.Empty).Trim();
        string trimmedBody = (body ?? string.Empty).Trim();
        if (trimmedTitle.Length is < 1 or > 150 || trimmedBody.Length is < 1 or > 5000)
        {
            return Result<NewsPost>.Fail(new RuleViolation(RuleCodes.InvalidValue, "Otsikko on 1–150 ja teksti 1–5000 merkkiä."));
        }

        return Result<NewsPost>.Ok(new NewsPost(Guid.NewGuid(), trimmedTitle, trimmedBody, authorId, now));
    }
}
