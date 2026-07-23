using System.ComponentModel.DataAnnotations;

namespace SafetyOrbit.Web.Models.DuplicateCheck;

public class MarkDuplicateViewModel
{
    public long PvCaseId { get; set; }

    public long DuplicateOfPvCaseId { get; set; }

    [Required(ErrorMessage = "Remarks are required.")]
    [StringLength(2000)]
    public string Remarks { get; set; } = string.Empty;
}
