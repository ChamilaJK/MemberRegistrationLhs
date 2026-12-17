using System.Text.Json.Serialization;

namespace FunctionApp.Models;

public sealed record LegacyMemberEnvelope
{
    [JsonPropertyName("member")]
    public required LegacyMemberModel Member { get; init; }
}

public sealed record LegacyMemberModel
{
    [JsonPropertyName("given_name")]
    public required string GivenName { get; init; }

    [JsonPropertyName("family_name")]
    public required string FamilyName { get; init; }

    [JsonPropertyName("dob")]
    public required string Dob { get; init; }

    [JsonPropertyName("contact")]
    public required LegacyContactModel Contact { get; init; }

    [JsonPropertyName("plan_code")]
    public required string PlanCode { get; init; }

    [JsonPropertyName("source")]
    public string Source { get; init; } = "MILKYWAY";
}

public sealed record LegacyContactModel
{
    [JsonPropertyName("email")]
    public required string Email { get; init; }
}
