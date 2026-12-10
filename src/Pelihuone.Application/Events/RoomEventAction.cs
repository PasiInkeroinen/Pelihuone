namespace Pelihuone.Application.Events;

/// <summary>
/// Toiminto, jonka pyytäjä voi tehdä tapahtumalle nyt (ADR 0010). Käyttöliittymä näyttää painikkeet näiden mukaan.
/// </summary>
public enum RoomEventAction
{
    /// <summary>Peru ennen alkua, vain admin (säännöt 13 ja 20).</summary>
    Cancel,
}
