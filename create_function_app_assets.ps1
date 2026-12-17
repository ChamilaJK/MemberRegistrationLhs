# Run from inside MemberRegistrationExercise (where FunctionApp\ is located)
$folders = @(
    "FunctionApp\Models",
    "FunctionApp\Services",
    "FunctionApp\Functions"
)

foreach ($folder in $folders) {
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
}

@'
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
'@ | Set-Content -Path "FunctionApp\Models\CrmRegistrationModel.cs" -Encoding UTF8

@'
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
'@ | Set-Content -Path "FunctionApp\Models\LegacyMemberModel.cs" -Encoding UTF8

@'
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
'@ | Set-Content -Path "FunctionApp\Models\TranslationOutcome.cs" -Encoding UTF8

@'
using FunctionApp.Models;

namespace FunctionApp.Services;

public interface IMemberRegistrationService
{
    TranslationOutcome Translate(CrmRegistrationModel? input);
}
'@ | Set-Content -Path "FunctionApp\Services\IMemberRegistrationService.cs" -Encoding UTF8

@'
using System.Globalization;
using System.Net.Mail;
using FunctionApp.Models;

namespace FunctionApp.Services;

public sealed class MemberRegistrationService : IMemberRegistrationService
{
    private static readonly Dictionary<string, string> PlanCodeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Single"] = "S",
        ["Family"] = "F",
        ["Couple"] = "C"
    };

    private static readonly string[] AcceptedDateFormats =
    [
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "MM/dd/yyyy"
    ];

    public TranslationOutcome Translate(CrmRegistrationModel? input)
    {
        if (input is null)
        {
            return TranslationOutcome.Invalid([new FieldError("body", "Request payload cannot be null.")]);
        }

        var errors = new List<FieldError>();

        var firstName = input.FirstName?.Trim();
        if (string.IsNullOrWhiteSpace(firstName))
            errors.Add(new FieldError("firstName", "firstName is required."));

        var lastName = input.LastName?.Trim();
        if (string.IsNullOrWhiteSpace(lastName))
            errors.Add(new FieldError("lastName", "lastName is required."));

        var email = input.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            errors.Add(new FieldError("email", "email is required."));
        else if (!IsValidEmail(email))
            errors.Add(new FieldError("email", "email is not a plausible email address."));

        string? formattedDob = null;
        if (string.IsNullOrWhiteSpace(input.DateOfBirth))
        {
            errors.Add(new FieldError("dateOfBirth", "dateOfBirth is required."));
        }
        else if (!TryFormatDob(input.DateOfBirth.Trim(), out formattedDob))
        {
            errors.Add(new FieldError("dateOfBirth", "dateOfBirth must be a valid date (expected yyyy-MM-dd)."));
        }

        string? planCode = null;
        var membershipType = input.MembershipType?.Trim();
        if (string.IsNullOrWhiteSpace(membershipType))
        {
            errors.Add(new FieldError("membershipType", "membershipType is required."));
        }
        else if (!PlanCodeMap.TryGetValue(membershipType, out planCode))
        {
            errors.Add(new FieldError("membershipType", "membershipType must be one of: Single, Family, Couple."));
        }

        if (errors.Count > 0)
            return TranslationOutcome.Invalid(errors);

        var payload = new LegacyMemberEnvelope
        {
            Member = new LegacyMemberModel
            {
                GivenName = firstName!,
                FamilyName = lastName!,
                Dob = formattedDob!,
                Contact = new LegacyContactModel { Email = email! },
                PlanCode = planCode!,
                Source = "MILKYWAY"
            }
        };

        return TranslationOutcome.Valid(payload);
    }

    private static bool TryFormatDob(string rawDate, out string? formattedDob)
    {
        formattedDob = null;

        if (!DateTime.TryParseExact(
                rawDate,
                AcceptedDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            return false;
        }

        formattedDob = parsed.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        return true;
    }

    private static bool IsValidEmail(string email)
    {
        if (email.Any(char.IsWhiteSpace))
            return false;

        try
        {
            var addr = new MailAddress(email);
            if (!string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase))
                return false;

            var atIndex = email.IndexOf('@');
            if (atIndex <= 0 || atIndex >= email.Length - 1)
                return false;

            var domain = email[(atIndex + 1)..];
            var dotIndex = domain.LastIndexOf('.');
            return dotIndex > 0 && dotIndex < domain.Length - 1;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
'@ | Set-Content -Path "FunctionApp\Services\MemberRegistrationService.cs" -Encoding UTF8

@'
using System.Text.Json;
using System.Text.Json.Serialization;
using FunctionApp.Models;
using FunctionApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FunctionApp.Functions;

public sealed class MemberRegistrationFunction(
    IMemberRegistrationService registrationService,
    ILogger<MemberRegistrationFunction> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
        WriteIndented = true
    };

    [Function("MemberRegistration")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "registrations/translate")] HttpRequest req)
    {
        if (req.ContentLength is 0)
        {
            return new BadRequestObjectResult(new
            {
                error = "Validation failed",
                errors = new[] { new FieldError("body", "Request body is empty.") }
            });
        }

        CrmRegistrationModel? model;

        try
        {
            model = await JsonSerializer.DeserializeAsync<CrmRegistrationModel>(
                req.Body,
                SerializerOptions,
                req.HttpContext.RequestAborted);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Malformed JSON payload received.");
            return new BadRequestObjectResult(new
            {
                error = "Invalid JSON",
                errors = new[] { new FieldError("body", "Request body is not valid JSON.") }
            });
        }

        var outcome = registrationService.Translate(model);

        if (!outcome.IsValid)
        {
            return new BadRequestObjectResult(new
            {
                error = "Validation failed",
                errors = outcome.Errors
            });
        }

        return new OkObjectResult(outcome.Payload);
    }
}
'@ | Set-Content -Path "FunctionApp\Functions\MemberRegistrationFunction.cs" -Encoding UTF8

@'
using FunctionApp.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddSingleton<IMemberRegistrationService, MemberRegistrationService>();

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

builder.Build().Run();
'@ | Set-Content -Path "FunctionApp\Program.cs" -Encoding UTF8
