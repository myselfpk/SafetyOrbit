using SafetyOrbit.Web.Models.SubmissionValidation;

namespace SafetyOrbit.Web.Services.SubmissionValidation;

public interface ISubmissionReadinessValidationService
{
    Task<SubmissionReadinessValidationViewModel> ValidateCaseForSubmissionAsync(long caseId);
}
