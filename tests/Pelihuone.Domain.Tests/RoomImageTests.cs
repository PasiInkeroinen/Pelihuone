using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Tests;

/// <summary>
/// Kuvan testit: sääntö 30 (tyyppi tiedoston alusta, enimmäiskoko, kuvateksti).
/// </summary>
public sealed class RoomImageTests
{
    private const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>JPEG, PNG ja WebP tunnistetaan tiedoston alusta.</summary>
    /// <param name="format">Muoto.</param>
    /// <param name="expected">Odotettu sisältötyyppi.</param>
    [Theory]
    [InlineData("png", "image/png")]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("webp", "image/webp")]
    public void Luo_TunnettuMuoto_SisaltotyyppiAlusta(string format, string expected)
    {
        // spec 013 kriteeri 1
        byte[] data = Image(format, 100);

        RoomImage image = RoomImage.Create(ImageKind.RoomPhoto, data, " Pelihuone ovelta ", MaxBytes, Fixture.Admin900, Fixture.Now).Value;

        Assert.Equal(expected, image.ContentType);
        Assert.Equal(100, image.Size);
        Assert.Equal("Pelihuone ovelta", image.Caption);
    }

    /// <summary>Tekstitiedosto ei ole kuva, vaikka sen nimi olisi kuva.png.</summary>
    [Fact]
    public void Luo_Tekstia_HylkaaVirheellinenKuva()
    {
        // spec 013 kriteeri 4
        Result<RoomImage> image = RoomImage.Create(ImageKind.RoomPhoto, "ei kuva, vaan tekstiä"u8, null, MaxBytes, Fixture.Admin900, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidImage, image.Violation.Code);
    }

    /// <summary>Yli enimmäiskoon kuva hylätään; raja on parametri eikä koodissa.</summary>
    [Fact]
    public void Luo_YliEnimmaiskoon_HylkaaKuvaLiianSuuri()
    {
        // spec 013 kriteeri 5
        Assert.Equal(RuleCodes.ImageTooLarge, RoomImage.Create(ImageKind.RoomPhoto, Image("png", (int)MaxBytes + 1), null, MaxBytes, Fixture.Admin900, Fixture.Now).Violation.Code);
        Assert.Equal(RuleCodes.ImageTooLarge, RoomImage.Create(ImageKind.RoomPhoto, Image("png", 2048), null, 1024, Fixture.Admin900, Fixture.Now).Violation.Code);
    }

    /// <summary>Yli 200 merkin kuvateksti hylätään.</summary>
    [Fact]
    public void Luo_LiianPitkaKuvateksti_HylkaaVirheellinenArvo()
    {
        // spec 013 kriteeri 7
        Result<RoomImage> image = RoomImage.Create(ImageKind.FloorPlan, Image("png", 100), new string('a', 201), MaxBytes, Fixture.Admin900, Fixture.Now);

        Assert.Equal(RuleCodes.InvalidValue, image.Violation.Code);
    }

    /// <summary>
    /// Luo kuvatiedoston alun ja täyttää loput nollilla.
    /// </summary>
    /// <param name="format">png, jpeg tai webp.</param>
    /// <param name="length">Pituus tavuina.</param>
    /// <returns>Tavut.</returns>
    internal static byte[] Image(string format, int length)
    {
        byte[] data = new byte[length];
        byte[] header = format switch
        {
            "png" => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
            "jpeg" => [0xFF, 0xD8, 0xFF, 0xE0],
            _ => [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8],
        };
        header.CopyTo(data, 0);
        return data;
    }
}
