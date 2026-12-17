using FunctionApp.Models;

namespace FunctionApp.Services;

public interface IMemberRegistrationService
{
    TranslationOutcome Translate(CrmRegistrationModel? input);
}
