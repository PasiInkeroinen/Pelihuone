namespace Pelihuone.Infrastructure.Persistence;

/// <summary>
/// Kuvan tavut omassa taulussaan (ADR 0008). Tallennuksen yksityiskohta: Domain ei tunne tätä luokkaa.
/// </summary>
public sealed class RoomImageContent
{
    /// <summary>
    /// Luo rivin.
    /// </summary>
    /// <param name="imageId">Kuvan tunniste.</param>
    /// <param name="data">Tavut.</param>
    public RoomImageContent(Guid imageId, byte[] data)
    {
        ImageId = imageId;
        Data = data;
    }

    /// <summary>Kuvan tunniste.</summary>
    public Guid ImageId { get; private set; }

    /// <summary>Tavut.</summary>
    public byte[] Data { get; private set; }
}
