using System.Text.Json;
using System.Text.Json.Serialization;
using MemberRegistration.Models;
using MemberRegistration.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace MemberRegistration.Functions;

public sealed class MemberRegistrationFunction(
    IMemberRegistrationService registrationService,
    ILogger<MemberRegistrationFunction> logger)
{   
     private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    [Function("MemberRegistration")]
    public async Task<IActionResult> Run(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "post",
            Route = "registrations/translate")] HttpRequest req)
    {       
        var hasBody = req.ContentLength is not 0;
        if (req.ContentLength is null)
        {
            req.EnableBuffering();
            var position = req.Body.Position;
            var firstByte = new byte[1];
            hasBody = await req.Body.ReadAsync(firstByte.AsMemory(), req.HttpContext.RequestAborted) > 0;
            req.Body.Position = position;
        }

        CrmRegistrationModel? model = null;

        try
        {
            if (hasBody)
            {
                model = await JsonSerializer.DeserializeAsync<CrmRegistrationModel>(
                    req.Body,
                    SerializerOptions,
                    req.HttpContext.RequestAborted);
            }
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Malformed JSON payload received.");
            return new BadRequestObjectResult(new ErrorResponse(
                "Invalid JSON",
                [new FieldError("body", "Request body is not valid JSON.")]));
        }

        var outcome = registrationService.Translate(model);

        if (!outcome.IsValid)
        {
            return new BadRequestObjectResult(new ErrorResponse("Validation failed", outcome.Errors));
        }

        return new OkObjectResult(outcome.Payload);
    }
}
