using SafetyOrbit.Domain.Common;

namespace SafetyOrbit.Domain.Entities;

public sealed class RegulatoryReportingRule : BaseEntity
{
    public string RuleCode { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = "*";
    public string Authority { get; set; } = string.Empty;
    public string? ProductName { get; set; }
    public string? CaseSource { get; set; }
    public bool? IsSerious { get; set; }
    public string SubmissionType { get; set; } = "Initial";
    public string SubmissionFormat { get; set; } = "E2B(R3)";
    public int DueDays { get; set; }
    public bool UseWorkingDays { get; set; }
    public int Priority { get; set; } = 100;
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public string Status { get; set; } = "Draft";
    public string? ChangeReason { get; set; }
    public string? SubmittedForApprovalByUserId { get; set; }
    public DateTime? SubmittedForApprovalOnUtc { get; set; }
    public string? ApprovedByUserId { get; set; }
    public DateTime? ApprovedOnUtc { get; set; }
    public string? ApprovalMeaning { get; set; }
}
