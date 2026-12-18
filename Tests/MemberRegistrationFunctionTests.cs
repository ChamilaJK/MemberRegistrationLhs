using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MemberRegistration.Functions;
using MemberRegistration.Models;
using MemberRegistration.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using static MemberRegistration.Tests.RegistrationTestData;

namespace MemberRegistration.Tests;

public class MemberRegistrationFunctionTests
{
    private readonly MemberRegistrationService _service = new();

    [Fact]
    public async Task UnexpectedJsonField_IsIgnored()
    {
        const string json = """
            {
              "firstName": "Alex",
              "lastName": "Nguyen",
              "dateOfBirth": "1990-04-12",
              "email": "alex.nguyen@example.com",
              "membershipType": "Single",
              "registeredAt": "2026-06-01T09:00:00Z",
              "unexpectedField": { "nested": "ignored" }
            }
            """;

        var request = new DefaultHttpContext().Request;
        var bytes = Encoding.UTF8.GetBytes(json);
        using var body = new MemoryStream(bytes);
        request.Body = body;
        request.ContentLength = bytes.Length;
        var function = new MemberRegistrationFunction(_service, NullLogger<MemberRegistrationFunction>.Instance);

        var result = Assert.IsType<OkObjectResult>(await function.Run(request));
        var payload = Assert.IsType<LegacyMemberEnvelope>(result.Value);
        AssertLegacyPayload(payload);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("", false)]
    [InlineData("null", false)]
    public async Task EmptyOrNullBody_ReturnsBodyValidationError(string json, bool includeContentLength)
    {
        var result = Assert.IsType<BadRequestObjectResult>(await RunRequestAsync(json, includeContentLength));
        AssertErrorResponse(result, """
            {"error":"Validation failed","errors":[{"field":"body","message":"Request payload cannot be null."}]}
            """);
    }

    [Theory]
    [InlineData("{")]
    [InlineData(" ")]
    public async Task MalformedBodyWithoutContentLength_ReturnsInvalidJson(string json)
    {
        var result = Assert.IsType<BadRequestObjectResult>(await RunRequestAsync(json, false));
        AssertErrorResponse(result, """
            {"error":"Invalid JSON","errors":[{"field":"body","message":"Request body is not valid JSON."}]}
            """);
    }

    [Fact]
    public async Task ValidBodyWithoutContentLength_IsTranslated()
    {
        var json = JsonSerializer.Serialize(ValidInput());

        var result = Assert.IsType<OkObjectResult>(await RunRequestAsync(json, false));
        AssertLegacyPayload(Assert.IsType<LegacyMemberEnvelope>(result.Value));
    }

    private static void AssertErrorResponse(BadRequestObjectResult result, string expectedJson)
    {
        var response = Assert.IsType<ErrorResponse>(result.Value);
        var json = JsonSerializer.Serialize(response);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expectedJson), JsonNode.Parse(json)),
            $"Unexpected error JSON: {json}");
    }

    private async Task<IActionResult> RunRequestAsync(string json, bool includeContentLength)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        var pipe = new Pipe();
        await pipe.Writer.WriteAsync(bytes);
        await pipe.Writer.CompleteAsync();
        await using var body = pipe.Reader.AsStream();
        var request = new DefaultHttpContext().Request;
        request.Body = body;
        if (includeContentLength)
        {
            request.ContentLength = bytes.Length;
        }

        var function = new MemberRegistrationFunction(_service, NullLogger<MemberRegistrationFunction>.Instance);
        return await function.Run(request);
    }
}
