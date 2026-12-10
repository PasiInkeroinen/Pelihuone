namespace Pelihuone.Application.Content;

/// <summary>
/// Kuvan tavut ja sisältötyyppi jakamista varten (spec 013 kriteeri 2).
/// </summary>
/// <param name="Id">Tunniste, myös välimuistin tunniste: kuva ei muutu, uusi lataus on uusi kuva.</param>
/// <param name="ContentType">Sisältötyyppi.</param>
/// <param name="Data">Tavut.</param>
public sealed record ImageContent(Guid Id, string ContentType, byte[] Data);
