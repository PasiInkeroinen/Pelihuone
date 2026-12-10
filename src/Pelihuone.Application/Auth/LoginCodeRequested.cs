namespace Pelihuone.Application.Auth;

/// <summary>
/// Koodi on lähetetty. Ei sisällä koodia eikä osoitetta, eikä kerro, oliko käyttäjä jo olemassa (spec 005 kriteerit 2 ja 3).
/// </summary>
/// <param name="Validity">Kuinka kauan koodi on voimassa.</param>
public sealed record LoginCodeRequested(TimeSpan Validity);
