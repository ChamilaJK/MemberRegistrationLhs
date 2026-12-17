namespace FunctionApp.Models;

public sealed record FieldError(string Field, string Message);

public sealed record TranslationOutcome
{
    public bool IsValid { get; init; }
    public LegacyMemberEnvelope? Payload { get; init; }
    public IReadOnlyList<FieldError> Errors { get; init; } = [];

    public static TranslationOutcome Valid(LegacyMemberEnvelope payload) =>
        new() { IsValid = true, Payload = payload };

    public static TranslationOutcome Invalid(IEnumerable<FieldError> errors) =>
        new() { IsValid = false, Errors = errors.ToList() };
}
