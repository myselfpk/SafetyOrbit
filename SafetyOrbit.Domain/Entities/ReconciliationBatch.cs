using SafetyOrbit.Domain.Common;
namespace SafetyOrbit.Domain.Entities;
public class ReconciliationBatch : BaseEntity
{
    public string BatchNo { get; set; } = ""; public string PartnerName { get; set; } = ""; public string SourceType { get; set; } = "";
    public DateTime PeriodFrom { get; set; } public DateTime PeriodTo { get; set; } public DateTime DueDate { get; set; }
    public int ExpectedCaseCount { get; set; } public int ReceivedCaseCount { get; set; } public string Status { get; set; } = "Open";
    public string? AssignedReviewerUserId { get; set; } public DateTime? ApprovedOnUtc { get; set; } public string? ApprovedByUserId { get; set; }
    public string? ApprovalMeaning { get; set; } public string? ApprovalHash { get; set; } public string? Remarks { get; set; }
    public ICollection<ReconciliationItem> Items { get; set; } = new List<ReconciliationItem>();
}
