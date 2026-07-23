namespace SafetyOrbit.Web.Services.ReportingRules;

public sealed record RegulatoryRuleEvaluationInput(
    DateTime ReceiptDate, string? Country, string? ProductName, string? CaseSource, bool IsSerious);

public sealed record RegulatoryRuleEvaluationResult(
    long RuleId, string RuleCode, int Version, string RuleName, string Country, string Authority,
    string SubmissionType, string SubmissionFormat, DateTime DueDate, int DueDays, bool UseWorkingDays);

public sealed record ObligationGenerationResult(int Created, int AlreadyExisting, IReadOnlyList<RegulatoryRuleEvaluationResult> Evaluations);
