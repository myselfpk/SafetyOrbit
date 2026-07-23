namespace SafetyOrbit.Web.Services.CaseIntake;

public sealed class CaseIntakeValidationResult
{
    public IReadOnlyList<CaseIntakeValidationIssue> BlockingIssues { get; init; } = Array.Empty<CaseIntakeValidationIssue>();
}
