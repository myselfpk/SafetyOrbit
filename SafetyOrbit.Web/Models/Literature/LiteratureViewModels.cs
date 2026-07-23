using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SafetyOrbit.Web.Models.Literature;

public sealed class LiteratureIndexViewModel
{
    public string? Status { get; set; }
    public string? Search { get; set; }
    public List<LiteratureListItemViewModel> Items { get; set; } = new();
}
public sealed class LiteratureListItemViewModel
{
    public long Id { get; set; } public string LiteratureNo { get; set; } = ""; public string ArticleTitle { get; set; } = "";
    public string SourceDatabase { get; set; } = ""; public string? ProductName { get; set; } public string ScreeningStatus { get; set; } = "";
    public string? ScreeningDecision { get; set; } public DateTime ScreeningDueDate { get; set; } public bool IsDuplicate { get; set; }
    public string? CaseNo { get; set; }
}
public sealed class LiteratureCreateViewModel
{
    [Required, StringLength(100)] public string SourceDatabase { get; set; } = "";
    [StringLength(4000)] public string? SearchStrategy { get; set; }
    [DataType(DataType.Date)] public DateTime? SearchFromDate { get; set; }
    [DataType(DataType.Date)] public DateTime? SearchToDate { get; set; }
    [Required, DataType(DataType.Date)] public DateTime IdentifiedDate { get; set; } = DateTime.Today;
    [Required, StringLength(1000)] public string ArticleTitle { get; set; } = "";
    [StringLength(2000)] public string? Authors { get; set; }
    [StringLength(500)] public string? Journal { get; set; }
    [Range(1900, 2200)] public int? PublicationYear { get; set; }
    [StringLength(200)] public string? Doi { get; set; }
    [StringLength(50)] public string? Pmid { get; set; }
    [StringLength(2000)] public string? Citation { get; set; }
    [StringLength(8000)] public string? AbstractText { get; set; }
    [StringLength(250)] public string? ProductName { get; set; }
    [StringLength(250)] public string? EventTerm { get; set; }
    [Required] public string AssignedReviewerUserId { get; set; } = "";
    [Required, DataType(DataType.Date)] public DateTime ScreeningDueDate { get; set; } = DateTime.Today.AddDays(7);
    public IFormFile? ArticleFile { get; set; }
    public List<SelectListItem> ReviewerOptions { get; set; } = new();
}
public sealed class LiteratureScreenViewModel
{
    public long Id { get; set; } public string LiteratureNo { get; set; } = ""; public string ArticleTitle { get; set; } = "";
    [Required] public string ScreeningDecision { get; set; } = "";
    [Required, StringLength(2000)] public string DecisionReason { get; set; } = "";
    public bool IsPotentialSafetyCase { get; set; }
}
