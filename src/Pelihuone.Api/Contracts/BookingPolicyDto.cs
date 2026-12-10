using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varausasetukset minuutteina; horisontti päivinä (pyyntö ja vastaus).
/// </summary>
/// <param name="TimeUnit">Aikayksikkö.</param>
/// <param name="MinimumDuration">Vähimmäiskesto.</param>
/// <param name="MaximumDuration">Enimmäiskesto.</param>
/// <param name="DailyQuota">Päiväkiintiö.</param>
/// <param name="HorizonDays">Varaushorisontti päivinä.</param>
public sealed record BookingPolicyDto(
    [property: JsonPropertyName("aikayksikko")] int? TimeUnit,
    [property: JsonPropertyName("vahimmaiskesto")] int? MinimumDuration,
    [property: JsonPropertyName("enimmaiskesto")] int? MaximumDuration,
    [property: JsonPropertyName("paivakiintio")] int? DailyQuota,
    [property: JsonPropertyName("varaushorisonttiPaivina")] int? HorizonDays);
