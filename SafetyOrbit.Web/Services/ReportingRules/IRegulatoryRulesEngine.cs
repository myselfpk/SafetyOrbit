namespace SafetyOrbit.Web.Services.ReportingRules;

public interface IRegulatoryRulesEngine
{
    Task<IReadOnlyList<RegulatoryRuleEvaluationResult>> EvaluateAsync(RegulatoryRuleEvaluationInput input, CancellationToken ct = default);
    Task<ObligationGenerationResult> GenerateForCaseAsync(long caseId, string? userId, CancellationToken ct = default);
}
