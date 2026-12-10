namespace Pelihuone.Application.Shared;

/// <summary>
/// Tallennus hylkäsi muutoksen tietokannan varmistuksen takia (uniikki-indeksi, ADR 0002). Ei korvaa sääntöä 14 vaan vartioi sitä;
/// API palauttaa tästä sääntövirheen <c>paallekkainen-varaus</c>.
/// </summary>
public sealed class ConflictException : Exception
{
    /// <summary>
    /// Luo poikkeuksen.
    /// </summary>
    /// <param name="message">Kuvaus.</param>
    /// <param name="innerException">Tietokannan alkuperäinen poikkeus.</param>
    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
