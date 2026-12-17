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
            return TranslationOutcome.Invalid(
                [new FieldError("body", "Request payload cannot be null.")]);
        }

        var errors = new List<FieldError>();

        var firstName = input.FirstName?.Trim();
        if (string.IsNullOrWhiteSpace(firstName))
        {
            errors.Add(new FieldError("firstName", "firstName is required."));
        }

        var lastName = input.LastName?.Trim();
        if (string.IsNullOrWhiteSpace(lastName))
        {
            errors.Add(new FieldError("lastName", "lastName is required."));
        }

        var email = input.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add(new FieldError("email", "email is required."));
        }
        else if (!IsPlausibleEmail(email))
        {
            errors.Add(new FieldError("email", "email is not a plausible email address."));
        }

        string? formattedDob = null;
        if (string.IsNullOrWhiteSpace(input.DateOfBirth))
        {
            errors.Add(new FieldError("dateOfBirth", "dateOfBirth is required."));
        }
        else if (!TryFormatDob(input.DateOfBirth.Trim(), out formattedDob))
        {
            errors.Add(new FieldError(
                "dateOfBirth",
                "dateOfBirth must be a valid date."));
        }

        string? planCode = null;
        var membershipType = input.MembershipType?.Trim();
        if (string.IsNullOrWhiteSpace(membershipType))
        {
            errors.Add(new FieldError("membershipType", "membershipType is required."));
        }
        else if (!PlanCodeMap.TryGetValue(membershipType, out planCode))
        {
            errors.Add(new FieldError(
                "membershipType",
                "membershipType must be one of: Single, Family, Couple."));
        }

        if (errors.Count > 0)
        {
            return TranslationOutcome.Invalid(errors);
        }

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

    private static bool IsPlausibleEmail(string email)
    {
        if (email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);
            if (!string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var atIndex = email.IndexOf('@');
            if (atIndex <= 0 || atIndex >= email.Length - 1)
            {
                return false;
            }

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
