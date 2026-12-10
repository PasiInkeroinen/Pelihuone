using Pelihuone.Domain.Shared;
using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Virhe (rajapinta.md, Virheet): syy, viesti asiakkaan sanoin ja yksityiskohdat.
/// </summary>
/// <param name="Reason">Sääntövirheen tunnus.</param>
/// <param name="Message">Viesti suomeksi.</param>
/// <param name="Details">Yksityiskohdat.</param>
public sealed record ErrorResponse(
    [property: JsonPropertyName("syy")] string Reason,
    [property: JsonPropertyName("viesti")] string Message,
    [property: JsonPropertyName("tiedot")] IReadOnlyDictionary<string, string> Details)
{
    /// <summary>Tunnus pyynnölle, joka on rikki ennen kuin sääntöjä tarkistettiin.</summary>
    public const string InvalidRequest = "virheellinen-pyynto";

    /// <summary>
    /// Muodostaa virheen sääntövirheestä.
    /// </summary>
    /// <param name="violation">Sääntövirhe.</param>
    /// <returns>Virhe.</returns>
    public static ErrorResponse From(RuleViolation violation) => new(violation.Code, violation.Message, violation.Details);

    /// <summary>
    /// Muodostaa virheen rikkinäisestä pyynnöstä (400).
    /// </summary>
    /// <param name="message">Mikä pyynnössä on vialla.</param>
    /// <returns>Virhe.</returns>
    public static ErrorResponse Invalid(string message) => new(InvalidRequest, message, new Dictionary<string, string>());
}
