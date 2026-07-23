using SafetyOrbit.Domain.Common;
namespace SafetyOrbit.Domain.Entities;
public class SignalEvidence : BaseEntity
{
    public long SafetySignalId { get; set; } public SafetySignal SafetySignal { get; set; } = null!;
    public string EvidenceType { get; set; } = "Case"; public long? PvCaseId { get; set; } public PvCase? PvCase { get; set; }
    public string Reference { get; set; } = ""; public string? Summary { get; set; }
}
