using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Näyttönimen asetus.
/// </summary>
/// <param name="DisplayName">Näyttönimi.</param>
public sealed record SetDisplayNameRequest([property: JsonPropertyName("nayttonimi")] string? DisplayName);
