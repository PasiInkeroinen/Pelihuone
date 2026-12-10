using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Pelipisteen tilan muutos.
/// </summary>
/// <param name="Status">Tila: <c>kaytossa</c> tai <c>huollossa</c>.</param>
public sealed record SetStationStatusRequest([property: JsonPropertyName("tila")] string? Status);
