using SafetyOrbit.Web.Models.ClosureValidation;

namespace SafetyOrbit.Web.Services.CaseClosure;

public interface ICaseClosureValidationService
{
    Task<CaseClosureValidationViewModel> ValidateCaseForClosureAsync(long caseId);
}