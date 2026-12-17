namespace FunctionApp.Models;

public sealed record CrmRegistrationModel
{
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? DateOfBirth { get; init; }
    public string? Email { get; init; }
    public string? MembershipType { get; init; }
    public string? RegisteredAt { get; init; }
}
