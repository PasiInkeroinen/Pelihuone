using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Avaus- ja sulkemisaika muodossa <c>07:00</c>.
/// </summary>
/// <param name="Opens">Avaus.</param>
/// <param name="Closes">Sulkeminen.</param>
public sealed record OpeningTimeDto(
    [property: JsonPropertyName("aukeaa")] string? Opens,
    [property: JsonPropertyName("sulkeutuu")] string? Closes);
