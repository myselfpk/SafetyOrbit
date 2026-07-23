using SafetyOrbit.Web.Models.PvCase;

namespace SafetyOrbit.Web.Services.CaseIntake;

public sealed class CaseIntakeValidationService : ICaseIntakeValidationService
{
    public CaseIntakeValidationResult Validate(PvCaseIntakeViewModel model)
    {
        var issues = new List<CaseIntakeValidationIssue>();

        if (string.IsNullOrWhiteSpace(model.CaseSource))
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.CaseSource),
                Message = "Case source is required."
            });
        }

        if (model.ReceiptDate.Date > DateTime.Today)
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.ReceiptDate),
                Message = "Receipt date cannot be a future date."
            });
        }

        if (model.IsReporterIdentifiable && string.IsNullOrWhiteSpace(model.InitialReporterName))
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.InitialReporterName),
                Message = "Reporter name is required when 'Identifiable Reporter' is selected."
            });
        }

        if (model.IsPatientIdentifiable && string.IsNullOrWhiteSpace(model.InitialPatientIdentifier))
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.InitialPatientIdentifier),
                Message = "Patient identifier is required when 'Identifiable Patient' is selected."
            });
        }

        if (model.IsSuspectProductAvailable && string.IsNullOrWhiteSpace(model.InitialProductName))
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.InitialProductName),
                Message = "Suspect product is required when 'Suspect Product Available' is selected."
            });
        }

        if (model.IsAdverseEventAvailable && string.IsNullOrWhiteSpace(model.InitialEventTerm))
        {
            issues.Add(new CaseIntakeValidationIssue
            {
                FieldName = nameof(model.InitialEventTerm),
                Message = "Adverse event is required when 'Adverse Event Available' is selected."
            });
        }

        return new CaseIntakeValidationResult
        {
            BlockingIssues = issues
        };
    }
}
