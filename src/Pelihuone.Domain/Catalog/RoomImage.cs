using Pelihuone.Domain.Shared;

namespace Pelihuone.Domain.Catalog;

/// <summary>
/// Kuva tilasta tai pohjapiirros (ADR 0008). Entiteetti kantaa tiedot; tavut tallennetaan erikseen, jotta lista ei lataa niitä.
/// </summary>
public sealed class RoomImage
{
    private const int MaxCaptionLength = 200;

    private RoomImage(Guid id, ImageKind kind, string contentType, long size, string caption, Guid uploadedBy, DateTimeOffset uploadedAt)
    {
        Id = id;
        Kind = kind;
        ContentType = contentType;
        Size = size;
        Caption = caption;
        UploadedBy = uploadedBy;
        UploadedAt = uploadedAt;
    }

    // EF Core luo olion tällä ja täyttää ominaisuudet tietokannasta.
    private RoomImage()
    {
        ContentType = null!;
        Caption = null!;
    }

    /// <summary>Tunniste.</summary>
    public Guid Id { get; private set; }

    /// <summary>Laji.</summary>
    public ImageKind Kind { get; private set; }

    /// <summary>Sisältötyyppi tiedoston alusta: <c>image/jpeg</c>, <c>image/png</c> tai <c>image/webp</c>.</summary>
    public string ContentType { get; private set; }

    /// <summary>Koko tavuina.</summary>
    public long Size { get; private set; }

    /// <summary>Kuvateksti; voi olla tyhjä.</summary>
    public string Caption { get; private set; }

    /// <summary>Lataaja (admin).</summary>
    public Guid UploadedBy { get; private set; }

    /// <summary>Lisäyshetki.</summary>
    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>
    /// Luo kuvan. Toteuttaa säännön 30: tyyppi tunnistetaan tiedoston alusta (JPEG, PNG tai WebP), koko on enintään
    /// <paramref name="maxBytes"/>, ja kuvateksti on enintään 200 merkkiä. Tarkistusjärjestys: tyyppi, koko, kuvateksti.
    /// </summary>
    /// <param name="kind">Laji.</param>
    /// <param name="data">Tiedoston tavut.</param>
    /// <param name="caption">Kuvateksti tai <c>null</c>.</param>
    /// <param name="maxBytes">Enimmäiskoko (asetus).</param>
    /// <param name="uploadedBy">Lataaja.</param>
    /// <param name="now">Nyt-hetki.</param>
    /// <returns>Kuva tai sääntövirhe <c>virheellinen-kuva</c>, <c>kuva-liian-suuri</c> tai <c>virheellinen-arvo</c>.</returns>
    public static Result<RoomImage> Create(ImageKind kind, ReadOnlySpan<byte> data, string? caption, long maxBytes, Guid uploadedBy, DateTimeOffset now)
    {
        string? contentType = DetectContentType(data);
        if (contentType is null)
        {
            return Result<RoomImage>.Fail(new RuleViolation(RuleCodes.InvalidImage, "Kuvan pitää olla JPEG, PNG tai WebP."));
        }

        if (data.Length > maxBytes)
        {
            return Result<RoomImage>.Fail(new RuleViolation(
                RuleCodes.ImageTooLarge,
                $"Kuva saa olla enintään {maxBytes / (1024 * 1024)} Mt.",
                new Dictionary<string, string> { ["enimmaiskoko"] = maxBytes.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
        }

        string trimmed = caption?.Trim() ?? string.Empty;
        if (trimmed.Length > MaxCaptionLength)
        {
            return Result<RoomImage>.Fail(new RuleViolation(RuleCodes.InvalidValue, $"Kuvateksti on enintään {MaxCaptionLength} merkkiä."));
        }

        return Result<RoomImage>.Ok(new RoomImage(Guid.NewGuid(), kind, contentType, data.Length, trimmed, uploadedBy, now));
    }

    // Tiedoston alun tunnisteet ("magic numbers"); pääte tai ilmoitettu tyyppi ei riitä (ADR 0008).
    private static string? DetectContentType(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }
}
