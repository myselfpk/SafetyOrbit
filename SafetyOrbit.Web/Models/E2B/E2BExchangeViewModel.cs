using System.ComponentModel.DataAnnotations;

namespace SafetyOrbit.Web.Models.E2B;

public sealed class E2BExchangeViewModel
{
    public List<E2BTransmissionItemViewModel> Items { get; set; } = new();
}

public sealed class E2BTransmissionItemViewModel
{
    public long Id { get; set; }
    public string MessageId { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? CaseNo { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public string? ValidationErrors { get; set; }
    public string? AcknowledgementCode { get; set; }
}

public sealed class E2BImportViewModel
{
    [Required] public IFormFile XmlFile { get; set; } = null!;
}
