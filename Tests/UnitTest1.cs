using System.Text.Json;
using System.Text.Json.Serialization;
using FunctionApp.Models;
using FunctionApp.Services;

namespace Tests;

public class MemberRegistrationServiceTests
{
    private readonly MemberRegistrationService _service = new();

    [Fact]
    public void ValidRegistration_MapsToLegacyPayload()
    {
        var outcome = _service.Translate(ValidInput());

        Assert.True(outcome.IsValid);
        Assert.NotNull(outcome.Payload);
        Assert.Equal("Alex", outcome.Payload.Member.GivenName);
        Assert.Equal("Nguyen", outcome.Payload.Member.FamilyName);
        Assert.Equal("12/04/1990", outcome.Payload.Member.Dob);
        Assert.Equal("alex.nguyen@example.com", outcome.Payload.Member.Contact.Email);
        Assert.Equal("S", outcome.Payload.Member.PlanCode);
        Assert.Equal("MILKYWAY", outcome.Payload.Member.Source);
    }

    [Theory]
    [InlineData("firstName", null)]
    [InlineData("lastName", "")]
    [InlineData("dateOfBirth", " ")]
    [InlineData("email", null)]
    [InlineData("membershipType", "")]
    public void MissingRequiredField_ReturnsFieldError(string field, string? value)
    {
        var input = ValidInput() with { };
        input = field switch
        {
            "firstName" => input with { FirstName = value },
            "lastName" => input with { LastName = value },
            "dateOfBirth" => input with { DateOfBirth = value },
            "email" => input with { Email = value },
            "membershipType" => input with { MembershipType = value },
            _ => input
        };

        var outcome = _service.Translate(input);

        Assert.False(outcome.IsValid);
        Assert.Contains(outcome.Errors, error => error.Field == field);
    }

    [Fact]
    public void NullPayload_ReturnsBodyError()
    {
        var outcome = _service.Translate(null);

        Assert.False(outcome.IsValid);
        Assert.Contains(outcome.Errors, error => error.Field == "body");
    }

    [Fact]
    public void InvalidEmail_ReturnsEmailError()
    {
        var outcome = _service.Translate(ValidInput() with { Email = "not-an-email" });

        Assert.False(outcome.IsValid);
        Assert.Contains(outcome.Errors, error =>
            error.Field == "email" &&
            error.Message.Contains("plausible", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void InvalidMembershipType_ReturnsMembershipError()
    {
        var outcome = _service.Translate(ValidInput() with { MembershipType = "Premium" });

        Assert.False(outcome.IsValid);
        Assert.Contains(outcome.Errors, error => error.Field == "membershipType");
    }

    [Theory]
    [InlineData("Single", "S")]
    [InlineData("Family", "F")]
    [InlineData("Couple", "C")]
    public void MembershipType_MapsToPlanCode(string membershipType, string planCode)
    {
        var outcome = _service.Translate(ValidInput() with
        {
            MembershipType = membershipType
        });

        Assert.True(outcome.IsValid);
        Assert.Equal(planCode, outcome.Payload!.Member.PlanCode);
    }

    [Theory]
    [InlineData("1990-04-12", "12/04/1990")]
    [InlineData("12/04/1990", "12/04/1990")]
    [InlineData("12/31/1990", "31/12/1990")]
    public void DateOfBirth_IsConvertedToLegacyFormat(string dateOfBirth, string expected)
    {
        var outcome = _service.Translate(ValidInput() with
        {
            DateOfBirth = dateOfBirth
        });

        Assert.True(outcome.IsValid);
        Assert.Equal(expected, outcome.Payload!.Member.Dob);
    }

    [Fact]
    public void InvalidDate_ReturnsDateError()
    {
        var outcome = _service.Translate(ValidInput() with
        {
            DateOfBirth = "not-a-date"
        });

        Assert.False(outcome.IsValid);
        Assert.Contains(outcome.Errors, error => error.Field == "dateOfBirth");
    }

    [Fact]
    public void UnexpectedJsonField_IsIgnored()
    {
        const string json = """
            {
              "firstName": "Alex",
              "lastName": "Nguyen",
              "dateOfBirth": "1990-04-12",
              "email": "alex.nguyen@example.com",
              "membershipType": "Single",
              "unexpectedField": "ignored"
            }
            """;

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
        };

        var input = JsonSerializer.Deserialize<CrmRegistrationModel>(json, options);
        var outcome = _service.Translate(input);

        Assert.True(outcome.IsValid);
        Assert.Equal("S", outcome.Payload!.Member.PlanCode);
    }

    private static CrmRegistrationModel ValidInput() => new()
    {
        FirstName = "Alex",
        LastName = "Nguyen",
        DateOfBirth = "1990-04-12",
        Email = "alex.nguyen@example.com",
        MembershipType = "Single",
        RegisteredAt = "2026-06-01T09:00:00Z"
    };
}