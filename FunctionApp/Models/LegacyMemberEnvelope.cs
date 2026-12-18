using System.Text.Json.Serialization;

namespace MemberRegistration.Models;

public sealed record LegacyMemberEnvelope
{
    [JsonPropertyName("member")]
    public required LegacyMemberModel Member { get; init; }
}
