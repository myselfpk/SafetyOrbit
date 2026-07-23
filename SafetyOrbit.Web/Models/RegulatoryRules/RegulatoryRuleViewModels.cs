using System.ComponentModel.DataAnnotations;
using SafetyOrbit.Web.Services.ReportingRules;

namespace SafetyOrbit.Web.Models.RegulatoryRules;

public sealed class RegulatoryRuleEditViewModel
{
    public long Id { get; set; }
    [Required, StringLength(50)] public string RuleCode { get; set; } = "";
    public int Version { get; set; } = 1;
    [Required, StringLength(250)] public string Name { get; set; } = "";
    [Required] public string Country { get; set; } = "*";
    [Required] public string Authority { get; set; } = "";
    public string? ProductName { get; set; }
    public string? CaseSource { get; set; }
    public bool? IsSerious { get; set; }
    [Required] public string SubmissionType { get; set; } = "Initial";
    [Required] public string SubmissionFormat { get; set; } = "E2B(R3)";
    [Range(0, 365)] public int DueDays { get; set; } = 15;
    public bool UseWorkingDays { get; set; }
    [Range(1, 9999)] public int Priority { get; set; } = 100;
    [DataType(DataType.Date)] public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    [DataType(DataType.Date)] public DateTime? EffectiveTo { get; set; }
    [Required, StringLength(2000)] public string ChangeReason { get; set; } = "Initial configuration";
}

public sealed class RegulatoryRuleSimulatorViewModel
{
    [DataType(DataType.Date)] public DateTime ReceiptDate { get; set; } = DateTime.Today;
    public string? Country { get; set; }
    public string? ProductName { get; set; }
    public string? CaseSource { get; set; }
    public bool IsSerious { get; set; }
    public List<RegulatoryRuleEvaluationResult> Results { get; set; } = [];
}

public sealed class RegulatoryHolidayViewModel
{
    [Required] public string Country { get; set; } = "";
    [Required, DataType(DataType.Date)] public DateTime HolidayDate { get; set; } = DateTime.Today;
    [Required, StringLength(250)] public string Name { get; set; } = "";
}
