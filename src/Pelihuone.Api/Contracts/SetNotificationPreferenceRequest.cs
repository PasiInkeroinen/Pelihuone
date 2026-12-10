using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Tapahtumailmoitusten valinta (spec 011).
/// </summary>
/// <param name="EventNotifications">Halutaanko ilmoitukset tapahtumista.</param>
public sealed record SetNotificationPreferenceRequest([property: JsonPropertyName("tapahtumat")] bool? EventNotifications);
