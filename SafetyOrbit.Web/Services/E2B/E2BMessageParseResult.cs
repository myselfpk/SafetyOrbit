namespace SafetyOrbit.Web.Services.E2B;

public sealed class E2BMessageParseResult
{
    public bool IsValid => Errors.Count == 0;
    public string MessageId { get; set; } = string.Empty;
    public string MessageType { get; set; } = "ICSR";
    public string? CaseNo { get; set; }
    public string? AcknowledgedMessageId { get; set; }
    public string? AcknowledgementCode { get; set; }
    public string? AcknowledgementMessage { get; set; }
    public List<string> Errors { get; } = new();
}
