using SafetyOrbit.Domain.Common;
namespace SafetyOrbit.Domain.Entities;
public class ReconciliationItem : BaseEntity
{
    public long ReconciliationBatchId { get; set; } public ReconciliationBatch ReconciliationBatch { get; set; } = null!;
    public string PartnerCaseNo { get; set; } = ""; public long? PvCaseId { get; set; } public PvCase? PvCase { get; set; }
    public DateTime? PartnerReceiptDate { get; set; } public string? PartnerProduct { get; set; } public string? PartnerEvent { get; set; }
    public bool? PartnerIsSerious { get; set; } public string MatchStatus { get; set; } = "Unmatched"; public string? DiscrepancyDetails { get; set; }
    public string? ResolutionStatus { get; set; } public string? ResolutionReason { get; set; } public string? CorrectiveAction { get; set; }
    public string? ResolvedByUserId { get; set; } public DateTime? ResolvedOnUtc { get; set; }
}
