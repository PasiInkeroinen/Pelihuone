using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Poikkeuspäivä: suljettu, kun ajat puuttuvat.
/// </summary>
/// <param name="Day">Päivä.</param>
/// <param name="Opens">Avaus tai puuttuu.</param>
/// <param name="Closes">Sulkeminen tai puuttuu.</param>
public sealed record OpeningExceptionResponse(
    [property: JsonPropertyName("paiva")] string Day,
    [property: JsonPropertyName("aukeaa")] string? Opens,
    [property: JsonPropertyName("sulkeutuu")] string? Closes);
