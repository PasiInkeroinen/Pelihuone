using System.Text.Json.Serialization;

namespace Pelihuone.Api.Contracts;

/// <summary>
/// Roolin anto.
/// </summary>
/// <param name="Role">Rooli: <c>opiskelija</c> tai <c>admin</c>.</param>
public sealed record AssignRoleRequest([property: JsonPropertyName("rooli")] string? Role);
