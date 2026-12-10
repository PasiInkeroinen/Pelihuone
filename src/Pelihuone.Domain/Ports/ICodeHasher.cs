namespace Pelihuone.Domain.Ports;

/// <summary>
/// Kirjautumiskoodin ja istuntotunnisteen tiivistys ja satunnaisuus. Selväkielistä arvoa ei tallenneta (kielto 8, ADR 0003).
/// </summary>
public interface ICodeHasher
{
    /// <summary>
    /// Tiivistää arvon suolan kanssa.
    /// </summary>
    /// <param name="value">Kirjautumiskoodi tai istuntotunniste.</param>
    /// <returns>Tiiviste.</returns>
    string Hash(string value);

    /// <summary>
    /// Luo uuden istuntotunnisteen (32 satunnaista tavua, base64url).
    /// </summary>
    /// <returns>Istuntotunniste.</returns>
    string NewSessionToken();

    /// <summary>
    /// Luo uuden kirjautumiskoodin (6 satunnaista numeroa, ADR 0003).
    /// </summary>
    /// <returns>Koodi.</returns>
    string NewLoginCode();
}
