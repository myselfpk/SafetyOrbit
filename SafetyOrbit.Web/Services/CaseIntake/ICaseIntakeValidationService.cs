using SafetyOrbit.Web.Models.PvCase;

namespace SafetyOrbit.Web.Services.CaseIntake;

public interface ICaseIntakeValidationService
{
    CaseIntakeValidationResult Validate(PvCaseIntakeViewModel model);
}
