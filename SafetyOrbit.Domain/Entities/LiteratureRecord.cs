using SafetyOrbit.Domain.Common;

namespace SafetyOrbit.Domain.Entities;

public class LiteratureRecord : BaseEntity
{
    public string LiteratureNo { get; set; } = string.Empty;
    public string SourceDatabase { get; set; } = string.Empty;
    public string? SearchStrategy { get; set; }
    public DateTime? SearchFromDate { get; set; }
    public DateTime? SearchToDate { get; set; }
    public DateTime IdentifiedDate { get; set; }
    public string ArticleTitle { get; set; } = string.Empty;
    public string? Authors { get; set; }
    public string? Journal { get; set; }
    public int? PublicationYear { get; set; }
    public string? Doi { get; set; }
    public string? Pmid { get; set; }
    public string? Citation { get; set; }
    public string? AbstractText { get; set; }
    public string? ProductName { get; set; }
    public string? EventTerm { get; set; }
    public bool IsPotentialSafetyCase { get; set; }
    public bool IsDuplicate { get; set; }
    public long? DuplicateOfLiteratureRecordId { get; set; }
    public LiteratureRecord? DuplicateOfLiteratureRecord { get; set; }
    public string ScreeningStatus { get; set; } = "Pending";
    public string? ScreeningDecision { get; set; }
    public string? DecisionReason { get; set; }
    public string? AssignedReviewerUserId { get; set; }
    public DateTime ScreeningDueDate { get; set; }
    public DateTime? ReviewedOnUtc { get; set; }
    public string? ReviewedByUserId { get; set; }
    public long? LinkedPvCaseId { get; set; }
    public PvCase? LinkedPvCase { get; set; }
    public string? OriginalFileName { get; set; }
    public string? StoredFileName { get; set; }
    public string? FilePath { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
}
