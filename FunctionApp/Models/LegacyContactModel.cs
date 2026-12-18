using System.Text.Json.Serialization;

namespace MemberRegistration.Models;

public sealed record LegacyContactModel
{
    [JsonPropertyName("email")]
    public required string Email { get; init; }
}
