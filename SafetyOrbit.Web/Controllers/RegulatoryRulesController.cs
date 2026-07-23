using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Web.Models.RegulatoryRules;
using SafetyOrbit.Web.Services.ReportingRules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class RegulatoryRulesController : Controller
{
    private readonly ApplicationDbContext _db; private readonly UserManager<ApplicationUser> _users; private readonly IRegulatoryRulesEngine _engine;
    public RegulatoryRulesController(ApplicationDbContext db, UserManager<ApplicationUser> users, IRegulatoryRulesEngine engine) { _db=db; _users=users; _engine=engine; }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Holidays = await _db.RegulatoryHolidays.AsNoTracking().Where(x=>!x.IsDeleted).OrderBy(x=>x.Country).ThenBy(x=>x.HolidayDate).ToListAsync(ct);
        return View(await _db.RegulatoryReportingRules.AsNoTracking().Where(x=>!x.IsDeleted).OrderBy(x=>x.RuleCode).ThenByDescending(x=>x.Version).ToListAsync(ct));
    }

    [HttpGet] public IActionResult Create()=>View("Edit",new RegulatoryRuleEditViewModel());
    [HttpGet]
    public async Task<IActionResult> Edit(long id,CancellationToken ct){var x=await _db.RegulatoryReportingRules.FindAsync([id],ct);if(x==null)return NotFound();if(x.Status!="Draft")return BadRequest("Only draft rules can be edited.");return View(new RegulatoryRuleEditViewModel{Id=x.Id,RuleCode=x.RuleCode,Version=x.Version,Name=x.Name,Country=x.Country,Authority=x.Authority,ProductName=x.ProductName,CaseSource=x.CaseSource,IsSerious=x.IsSerious,SubmissionType=x.SubmissionType,SubmissionFormat=x.SubmissionFormat,DueDays=x.DueDays,UseWorkingDays=x.UseWorkingDays,Priority=x.Priority,EffectiveFrom=x.EffectiveFrom,EffectiveTo=x.EffectiveTo,ChangeReason=x.ChangeReason??""});}

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(RegulatoryRuleEditViewModel m,CancellationToken ct)
    {
        if(m.EffectiveTo<m.EffectiveFrom)ModelState.AddModelError(nameof(m.EffectiveTo),"Effective end cannot precede start.");
        if(!ModelState.IsValid)return View("Edit",m);
        RegulatoryReportingRule x;
        if(m.Id==0){var max=await _db.RegulatoryReportingRules.Where(x=>x.RuleCode==m.RuleCode.Trim()).MaxAsync(x=>(int?)x.Version,ct)??0;x=new RegulatoryReportingRule{RuleCode=m.RuleCode.Trim(),Version=max+1,CreatedBy=_users.GetUserId(User)};_db.Add(x);}
        else{x=await _db.RegulatoryReportingRules.FindAsync([m.Id],ct)??throw new KeyNotFoundException();if(x.Status!="Draft")return BadRequest("Only draft rules can be edited.");}
        x.Name=m.Name.Trim();x.Country=m.Country.Trim();x.Authority=m.Authority.Trim();x.ProductName=Blank(m.ProductName);x.CaseSource=Blank(m.CaseSource);x.IsSerious=m.IsSerious;x.SubmissionType=m.SubmissionType.Trim();x.SubmissionFormat=m.SubmissionFormat.Trim();x.DueDays=m.DueDays;x.UseWorkingDays=m.UseWorkingDays;x.Priority=m.Priority;x.EffectiveFrom=m.EffectiveFrom.Date;x.EffectiveTo=m.EffectiveTo?.Date;x.ChangeReason=m.ChangeReason.Trim();x.ModifiedBy=_users.GetUserId(User);x.ModifiedOnUtc=DateTime.UtcNow;
        Audit("Regulatory Rule Draft Saved",$"{x.RuleCode} v{x.Version}",x.ChangeReason);await _db.SaveChangesAsync(ct);return RedirectToAction(nameof(Index));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(long id,CancellationToken ct){var x=await _db.RegulatoryReportingRules.FindAsync([id],ct);if(x==null)return NotFound();if(x.Status!="Draft")return BadRequest();x.Status="PendingApproval";x.SubmittedForApprovalByUserId=_users.GetUserId(User);x.SubmittedForApprovalOnUtc=DateTime.UtcNow;Audit("Regulatory Rule Submitted",$"{x.RuleCode} v{x.Version}",null);await _db.SaveChangesAsync(ct);return RedirectToAction(nameof(Index));}

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(long id,string approvalMeaning,CancellationToken ct)
    {
        var x=await _db.RegulatoryReportingRules.FindAsync([id],ct);if(x==null)return NotFound();var uid=_users.GetUserId(User);
        if(x.Status!="PendingApproval"){TempData["ErrorMessage"]="Only submitted rules can be approved.";return RedirectToAction(nameof(Index));}
        if(x.CreatedBy==uid||x.SubmittedForApprovalByUserId==uid){TempData["ErrorMessage"]="Rule creator/submitter cannot approve the same version.";return RedirectToAction(nameof(Index));}
        var prior=await _db.RegulatoryReportingRules.Where(r=>r.RuleCode==x.RuleCode&&r.Status=="Active"&&r.Id!=x.Id).ToListAsync(ct);foreach(var p in prior){p.Status="Retired";p.EffectiveTo=x.EffectiveFrom.AddDays(-1);p.ModifiedBy=uid;p.ModifiedOnUtc=DateTime.UtcNow;}
        x.Status="Active";x.ApprovedByUserId=uid;x.ApprovedOnUtc=DateTime.UtcNow;x.ApprovalMeaning=string.IsNullOrWhiteSpace(approvalMeaning)?"Approved for regulatory evaluation":approvalMeaning.Trim();Audit("Regulatory Rule Approved",$"{x.RuleCode} v{x.Version}",x.ApprovalMeaning);await _db.SaveChangesAsync(ct);return RedirectToAction(nameof(Index));
    }

    [HttpGet] public IActionResult Simulator()=>View(new RegulatoryRuleSimulatorViewModel());
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Simulator(RegulatoryRuleSimulatorViewModel m,CancellationToken ct){if(ModelState.IsValid)m.Results=(await _engine.EvaluateAsync(new(m.ReceiptDate,m.Country,m.ProductName,m.CaseSource,m.IsSerious),ct)).ToList();return View(m);}

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHoliday(RegulatoryHolidayViewModel m,CancellationToken ct){if(ModelState.IsValid&&!await _db.RegulatoryHolidays.AnyAsync(x=>!x.IsDeleted&&x.Country==m.Country&&x.HolidayDate==m.HolidayDate.Date,ct)){_db.Add(new RegulatoryHoliday{Country=m.Country.Trim(),HolidayDate=m.HolidayDate.Date,Name=m.Name.Trim(),CreatedBy=_users.GetUserId(User)});Audit("Regulatory Holiday Added",$"{m.Country}:{m.HolidayDate:yyyy-MM-dd}",m.Name);await _db.SaveChangesAsync(ct);}return RedirectToAction(nameof(Index));}
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHoliday(long id,CancellationToken ct){var x=await _db.RegulatoryHolidays.FindAsync([id],ct);if(x!=null){x.IsDeleted=true;x.ModifiedBy=_users.GetUserId(User);x.ModifiedOnUtc=DateTime.UtcNow;Audit("Regulatory Holiday Removed",$"{x.Country}:{x.HolidayDate:yyyy-MM-dd}",x.Name);await _db.SaveChangesAsync(ct);}return RedirectToAction(nameof(Index));}

    private void Audit(string action,string value,string? remarks)=>_db.AuditTrails.Add(new AuditTrail{EntityName="RegulatoryReportingRule",ActionType=action,NewValue=value,Remarks=remarks,PerformedByUserId=_users.GetUserId(User),PerformedByUserName=User.Identity?.Name,PerformedOnUtc=DateTime.UtcNow,CreatedBy=_users.GetUserId(User)});
    private static string? Blank(string? v)=>string.IsNullOrWhiteSpace(v)?null:v.Trim();
}
