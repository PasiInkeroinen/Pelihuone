using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Tiedotteen testit: otsikko ja teksti ovat ei-tyhjiä ja rajatun mittaisia; julkaisuhetki on nyt.
/// </summary>
public sealed class NewsPostTests
{
    /// <summary>Tiedote julkaistaan nyt-hetkellä.</summary>
    [Fact]
    public void Luo_OtsikkoJaTeksti_JulkaistaanNyt()
    {
        // spec 009 kriteeri 15
        NewsPost post = NewsPost.Create(" Uusi PC-7 ", " Tervetuloa pelaamaan. ", Fixture.Admin900, Fixture.Now).Value;

        Assert.Equal("Uusi PC-7", post.Title);
        Assert.Equal("Tervetuloa pelaamaan.", post.Body);
        Assert.Equal(Fixture.Admin900, post.AuthorId);
        Assert.Equal(Fixture.Now, post.PublishedAt);
    }

    /// <summary>Tyhjä tai liian pitkä otsikko tai teksti hylätään.</summary>
    /// <param name="titleLength">Otsikon pituus.</param>
    /// <param name="bodyLength">Tekstin pituus.</param>
    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    [InlineData(151, 10)]
    [InlineData(10, 5001)]
    public void Luo_TyhjaTaiLiianPitka_HylkaaVirheellinenArvo(int titleLength, int bodyLength)
    {
        Result<NewsPost> post = NewsPost.Create(new string('a', titleLength), new string('b', bodyLength), Fixture.Admin900, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, post.Violation.Code);
    }
}
