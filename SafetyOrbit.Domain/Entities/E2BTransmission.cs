using SafetyOrbit.Domain.Common;

namespace SafetyOrbit.Domain.Entities;

public class E2BTransmission : BaseEntity
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsDuplicateImport { get; set; }
    public long? PvCaseId { get; set; }
    public PvCase? PvCase { get; set; }
    public long? CaseRegulatorySubmissionId { get; set; }
    public CaseRegulatorySubmission? CaseRegulatorySubmission { get; set; }
    public string MessageId { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
    public string PayloadXml { get; set; } = string.Empty;
    public DateTime? QueuedOnUtc { get; set; }
    public DateTime? SentOnUtc { get; set; }
    public DateTime? AcknowledgedOnUtc { get; set; }
    public string? AcknowledgementCode { get; set; }
    public string? AcknowledgementMessage { get; set; }
    public string? ValidationErrors { get; set; }
    public int AttemptCount { get; set; }
}
