using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Varauksen siirto tai pidennys (spec 004). Pelkkä <c>loppu</c> on pidennys; muuten siirto, ja puuttuvat kentät pysyvät.
/// </summary>
/// <param name="StationCode">Uusi pelipiste.</param>
/// <param name="Start">Uusi alku aikavyöhykkeen kanssa.</param>
/// <param name="End">Uusi loppu aikavyöhykkeen kanssa.</param>
/// <param name="Mode">Uusi käyttötapa.</param>
public sealed record UpdateBookingRequest(
    [property: JsonPropertyName("pelipiste")] string? StationCode,
    [property: JsonPropertyName("alku")] string? Start,
    [property: JsonPropertyName("loppu")] string? End,
    [property: JsonPropertyName("kayttotapa")] string? Mode);
