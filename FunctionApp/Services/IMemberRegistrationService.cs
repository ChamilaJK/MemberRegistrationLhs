using MemberRegistration.Models;

namespace MemberRegistration.Services;

public interface IMemberRegistrationService
{
    TranslationOutcome Translate(CrmRegistrationModel? input);
}
