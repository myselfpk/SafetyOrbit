using SafetyOrbit.Domain.Common;
namespace SafetyOrbit.Domain.Entities;
public class SafetySignal : BaseEntity
{
    public string SignalNo { get; set; } = ""; public string Title { get; set; } = ""; public string ProductName { get; set; } = "";
    public string EventTerm { get; set; } = ""; public string Source { get; set; } = "Statistical Screening"; public DateTime DetectedOnUtc { get; set; }
    public int CaseCount { get; set; } public int SeriousCaseCount { get; set; } public decimal? Prr { get; set; } public decimal? Ror { get; set; }
    public string Status { get; set; } = "Detected"; public string Priority { get; set; } = "Medium"; public string? OwnerUserId { get; set; }
    public DateTime DueDate { get; set; } public string? ValidationConclusion { get; set; } public string? Assessment { get; set; }
    public string? AssessedByUserId { get; set; }
    public string? BenefitRiskImpact { get; set; } public string? RecommendedAction { get; set; } public string? FinalDecision { get; set; }
    public DateTime? ClosedOnUtc { get; set; } public string? ApprovedByUserId { get; set; } public DateTime? ApprovedOnUtc { get; set; }
    public string? ApprovalMeaning { get; set; } public string? ApprovalHash { get; set; }
    public ICollection<SignalEvidence> Evidence { get; set; } = new List<SignalEvidence>();
}
