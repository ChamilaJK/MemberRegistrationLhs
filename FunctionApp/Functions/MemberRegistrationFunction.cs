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
        [HttpTrigger(
            AuthorizationLevel.Function,
            "post",
            Route = "registrations/translate")] HttpRequest req)
    {
        if (req.ContentLength is 0)
        {
            return new BadRequestObjectResult(new
            {
                error = "Validation failed",
                errors = new[]
                {
                    new FieldError("body", "Request body is empty.")
                }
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
                errors = new[]
                {
                    new FieldError("body", "Request body is not valid JSON.")
                }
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
