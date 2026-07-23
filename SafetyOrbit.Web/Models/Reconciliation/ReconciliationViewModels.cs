using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace SafetyOrbit.Web.Models.Reconciliation;
public class ReconciliationCreateViewModel
{
 [Required,StringLength(250)] public string PartnerName{get;set;}=""; [Required] public string SourceType{get;set;}="Safety Partner";
 [Required,DataType(DataType.Date)] public DateTime PeriodFrom{get;set;}=DateTime.Today.AddMonths(-1); [Required,DataType(DataType.Date)] public DateTime PeriodTo{get;set;}=DateTime.Today;
 [Required,DataType(DataType.Date)] public DateTime DueDate{get;set;}=DateTime.Today.AddDays(10); [Range(0,int.MaxValue)] public int ExpectedCaseCount{get;set;}
 [Required] public string AssignedReviewerUserId{get;set;}=""; public string? Remarks{get;set;} public List<SelectListItem> Reviewers{get;set;}=new();
}
public class ReconciliationIndexItem{public long Id{get;set;}public string BatchNo{get;set;}="";public string PartnerName{get;set;}="";public DateTime PeriodFrom{get;set;}public DateTime PeriodTo{get;set;}public DateTime DueDate{get;set;}public int Expected{get;set;}public int Received{get;set;}public int Discrepancies{get;set;}public string Status{get;set;}="";}
public class ReconciliationDetailsViewModel{public long Id{get;set;}public string BatchNo{get;set;}="";public string PartnerName{get;set;}="";public string Status{get;set;}="";public List<ReconciliationItemViewModel> Items{get;set;}=new();}
public class ReconciliationItemViewModel{public long Id{get;set;}public string PartnerCaseNo{get;set;}="";public string? SafetyOrbitCaseNo{get;set;}public string? PartnerProduct{get;set;}public string? PartnerEvent{get;set;}public string MatchStatus{get;set;}="";public string? DiscrepancyDetails{get;set;}public string? ResolutionStatus{get;set;}}
public class ReconciliationImportViewModel{public long BatchId{get;set;}[Required]public IFormFile CsvFile{get;set;}=null!;}
public class ReconciliationResolveViewModel{public long Id{get;set;}[Required]public string ResolutionStatus{get;set;}="Resolved";[Required,StringLength(2000)]public string ResolutionReason{get;set;}="";[Required,StringLength(2000)]public string CorrectiveAction{get;set;}="";}
public class ReconciliationApproveViewModel{public long Id{get;set;}public string BatchNo{get;set;}="";[Required]public string ApprovalMeaning{get;set;}="I approve this reconciliation as complete and accurate.";[Required,DataType(DataType.Password)]public string Password{get;set;}="";}
