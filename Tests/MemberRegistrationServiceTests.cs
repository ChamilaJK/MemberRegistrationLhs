using System.Text.Json;
using MemberRegistration.Models;
using MemberRegistration.Services;
using static MemberRegistration.Tests.RegistrationTestData;

namespace MemberRegistration.Tests;

public class MemberRegistrationServiceTests
{
    private readonly MemberRegistrationService _service = new();

    [Fact]
    public void CrmJson_DeserializesWithDefaultCaseSensitiveOptions()
    {
        const string json = """
            {
              "firstName": "Alex",
              "lastName": "Nguyen",
              "dateOfBirth": "1990-04-12",
              "email": "alex.nguyen@example.com",
              "membershipType": "Single",
              "registeredAt": "2026-06-01T09:00:00Z"
            }
            """;

        Assert.Equal(ValidInput(), JsonSerializer.Deserialize<CrmRegistrationModel>(json));
    }

    [Fact]
    public void ValidRegistration_MapsToLegacyPayload()
    {
        var outcome = _service.Translate(ValidInput());

        Assert.True(outcome.IsValid);
        Assert.NotNull(outcome.Payload);
        AssertLegacyPayload(outcome.Payload);
    }

    [Theory]
    [InlineData("firstName", null)]
    [InlineData("firstName", "")]
    [InlineData("firstName", " ")]
    [InlineData("lastName", null)]
    [InlineData("lastName", "")]
    [InlineData("lastName", " ")]
    [InlineData("dateOfBirth", null)]
    [InlineData("dateOfBirth", "")]
    [InlineData("dateOfBirth", " ")]
    [InlineData("email", null)]
    [InlineData("email", "")]
    [InlineData("email", " ")]
    [InlineData("membershipType", null)]
    [InlineData("membershipType", "")]
    [InlineData("membershipType", " ")]
    public void MissingRequiredField_ReturnsFieldError(string field, string? value)
    {
        var input = ValidInput();
        input = field switch
        {
            "firstName" => input with { FirstName = value },
            "lastName" => input with { LastName = value },
            "dateOfBirth" => input with { DateOfBirth = value },
            "email" => input with { Email = value },
            "membershipType" => input with { MembershipType = value },
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };

        var outcome = _service.Translate(input);

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        var error = Assert.Single(outcome.Errors);
        Assert.Equal(field, error.Field);
        Assert.Equal($"{field} is required.", error.Message);
    }

    [Fact]
    public void MultipleInvalidFields_ReturnAllErrorsWithoutPayload()
    {
        var outcome = _service.Translate(new CrmRegistrationModel());

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        Assert.Equal(
            new[] { "dateOfBirth", "email", "firstName", "lastName", "membershipType" },
            outcome.Errors.Select(error => error.Field).OrderBy(field => field, StringComparer.Ordinal));
        Assert.All(outcome.Errors, error => Assert.Equal($"{error.Field} is required.", error.Message));
    }

    [Fact]
    public void NullPayload_ReturnsBodyError()
    {
        var outcome = _service.Translate(null);

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        var error = Assert.Single(outcome.Errors);
        Assert.Equal("body", error.Field);
        Assert.Equal("Request payload cannot be null.", error.Message);
    }

    [Fact]
    public void InvalidEmail_ReturnsEmailError()
    {
        var outcome = _service.Translate(ValidInput() with { Email = "not-an-email" });

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        var error = Assert.Single(outcome.Errors);
        Assert.Equal("email", error.Field);
        Assert.Contains("plausible", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvalidMembershipType_ReturnsMembershipError()
    {
        var outcome = _service.Translate(ValidInput() with { MembershipType = "Premium" });

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        var error = Assert.Single(outcome.Errors);
        Assert.Equal("membershipType", error.Field);
        Assert.Equal("membershipType must be one of: Single, Family, Couple.", error.Message);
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
    [InlineData("04/05/1990", "05/04/1990")]
    [InlineData("12/31/1990", "31/12/1990")]
    [InlineData("2000-02-29", "29/02/2000")]
    [InlineData("02/29/2000", "29/02/2000")]
    public void DateOfBirth_IsConvertedToLegacyFormat(string dateOfBirth, string expected)
    {
        var outcome = _service.Translate(ValidInput() with
        {
            DateOfBirth = dateOfBirth
        });

        Assert.True(outcome.IsValid);
        Assert.Equal(expected, outcome.Payload!.Member.Dob);
    }

    [Theory]
    [InlineData("not-a-date")]
    [InlineData("31/12/1990")]
    [InlineData("02/29/1900")]
    [InlineData("1990-04-12T00:00:00Z")]
    public void InvalidDate_ReturnsDateError(string dateOfBirth)
    {
        var outcome = _service.Translate(ValidInput() with
        {
            DateOfBirth = dateOfBirth
        });

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Payload);
        var error = Assert.Single(outcome.Errors);
        Assert.Equal("dateOfBirth", error.Field);
        Assert.Equal("dateOfBirth must be a valid date in yyyy-MM-dd or MM/dd/yyyy format.", error.Message);
    }

}