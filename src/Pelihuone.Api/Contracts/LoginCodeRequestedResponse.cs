using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Vastaus koodin pyyntöön: sama jokaiselle sallitun domainin osoitteelle, ei koodia eikä osoitetta (spec 005 kriteerit 2 ja 3).
/// </summary>
/// <param name="Message">Viesti asiakkaan sanoin.</param>
/// <param name="ValidMinutes">Koodin voimassaolo minuutteina.</param>
public sealed record LoginCodeRequestedResponse(
    [property: JsonPropertyName("viesti")] string Message,
    [property: JsonPropertyName("voimassaMinuutteina")] int ValidMinutes);
