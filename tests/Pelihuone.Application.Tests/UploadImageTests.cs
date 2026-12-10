using Pelihuone.Application.Content;
using Pelihuone.Domain.Catalog;
using Pelihuone.Domain.Shared;

namespace Pelihuone.Application.Tests;

/// <summary>
/// Lataa kuva -use casen testit: säännöt 20 ja 30 (spec 013).
/// </summary>
public sealed class UploadImageTests
{
    private readonly TestWorld _world = new();

    /// <summary>Uusi pohjapiirros korvaa vanhan tavuineen.</summary>
    [Fact]
    public async Task Lataa_ToinenPohjapiirros_KorvaaVanhan()
    {
        // spec 013 kriteeri 3
        Guid first = (await Upload(_world.Admin900, ImageKind.FloorPlan)).Value.Id;

        Guid second = (await Upload(_world.Admin900, ImageKind.FloorPlan)).Value.Id;

        Assert.Equal(second, Assert.Single(_world.Database.Images).Id);
        Assert.False(_world.Database.ImageData.ContainsKey(first));
        Assert.Equal(RuleCodes.NotFound, (await _world.Visitor.GetImage.Execute(new GetImageQuery(first), CancellationToken.None)).Violation.Code);
    }

    /// <summary>Kuvia tilasta on enintään asetuksen verran; pohjapiirros ei kuulu rajaan.</summary>
    [Fact]
    public async Task Lataa_YliEnimmaismaaran_HylkaaKuviaLiikaa()
    {
        // spec 013 kriteeri 6
        _world.Settings.RoomPhotosMax = 2;
        await Upload(_world.Admin900, ImageKind.RoomPhoto);
        await Upload(_world.Admin900, ImageKind.RoomPhoto);

        Result<RoomImageView> third = await Upload(_world.Admin900, ImageKind.RoomPhoto);
        Result<RoomImageView> floorPlan = await Upload(_world.Admin900, ImageKind.FloorPlan);

        Assert.Equal(RuleCodes.TooManyImages, third.Violation.Code);
        Assert.True(floorPlan.IsSuccess);
    }

    /// <summary>Opiskelija ei lataa eikä poista kuvia.</summary>
    [Fact]
    public async Task Lataa_Opiskelija_HylkaaEiOikeutta()
    {
        // spec 013 kriteeri 9
        Guid image = (await Upload(_world.Admin900, ImageKind.RoomPhoto)).Value.Id;

        Assert.Equal(RuleCodes.Forbidden, (await Upload(_world.User123, ImageKind.RoomPhoto)).Violation.Code);
        Assert.Equal(RuleCodes.Forbidden, (await _world.As(_world.User123).RemoveImage.Execute(new RemoveImageCommand(image), CancellationToken.None)).Violation.Code);
    }

    private Task<Result<RoomImageView>> Upload(Guid userId, ImageKind kind) =>
        _world.As(userId).UploadImage.Execute(new UploadImageCommand(kind, Png(), "Kuva"), CancellationToken.None);

    private static byte[] Png()
    {
        byte[] data = new byte[64];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(data, 0);
        return data;
    }
}
