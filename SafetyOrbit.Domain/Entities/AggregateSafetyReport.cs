using SafetyOrbit.Domain.Common;
namespace SafetyOrbit.Domain.Entities;
public class AggregateSafetyReport : BaseEntity
{
    public string ReportNo { get; set; } = ""; public string ReportType { get; set; } = ""; public string Title { get; set; } = "";
    public string? ProductName { get; set; } public DateTime PeriodFrom { get; set; } public DateTime PeriodTo { get; set; }
    public string Status { get; set; } = "Draft"; public int TotalCases { get; set; } public int SeriousCases { get; set; }
    public int NonSeriousCases { get; set; } public int FatalCases { get; set; } public int ExpectedCases { get; set; }
    public int UnexpectedCases { get; set; } public string SnapshotJson { get; set; } = "[]";
    public string? ExecutiveSummary { get; set; } public string? BenefitRiskConclusion { get; set; } public string? SafetyActions { get; set; }
    public DateTime GeneratedOnUtc { get; set; } public string? GeneratedByUserId { get; set; }
    public DateTime? ApprovedOnUtc { get; set; } public string? ApprovedByUserId { get; set; }
    public string? ApprovalMeaning { get; set; } public string? ApprovalHash { get; set; }
}
