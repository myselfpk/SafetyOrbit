using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Domain.Compliance;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Web.Models.Literature;
using SafetyOrbit.Web.Services.FileUpload;
using SafetyOrbit.Web.Services.ReportingRules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AuthenticatedPvUser)]
public sealed class LiteratureController : Controller
{
    private readonly ApplicationDbContext _context; private readonly UserManager<ApplicationUser> _users;
    private readonly IFileUploadSecurityService _files; private readonly IReportingDeadlineService _deadlines;
    public LiteratureController(ApplicationDbContext context, UserManager<ApplicationUser> users, IFileUploadSecurityService files, IReportingDeadlineService deadlines)
    { _context = context; _users = users; _files = files; _deadlines = deadlines; }

    [HttpGet]
    public async Task<IActionResult> Index(string? status, string? search, CancellationToken ct)
    {
        var query = _context.LiteratureRecords.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.ScreeningStatus == status);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.ArticleTitle.Contains(search) || (x.Doi != null && x.Doi.Contains(search)) || (x.Pmid != null && x.Pmid.Contains(search)) || (x.ProductName != null && x.ProductName.Contains(search)));
        var items = await query.OrderBy(x => x.ScreeningDueDate).Select(x => new LiteratureListItemViewModel
        { Id=x.Id, LiteratureNo=x.LiteratureNo, ArticleTitle=x.ArticleTitle, SourceDatabase=x.SourceDatabase, ProductName=x.ProductName,
          ScreeningStatus=x.ScreeningStatus, ScreeningDecision=x.ScreeningDecision, ScreeningDueDate=x.ScreeningDueDate,
          IsDuplicate=x.IsDuplicate, CaseNo=x.LinkedPvCase == null ? null : x.LinkedPvCase.CaseNo }).ToListAsync(ct);
        return View(new LiteratureIndexViewModel { Status=status, Search=search, Items=items });
    }

    [HttpGet]
    public async Task<IActionResult> Create() { var model = new LiteratureCreateViewModel(); await LoadReviewers(model); return View(model); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LiteratureCreateViewModel model, CancellationToken ct)
    {
        await LoadReviewers(model);
        if (model.SearchToDate < model.SearchFromDate) ModelState.AddModelError(nameof(model.SearchToDate), "Search end date cannot precede start date.");
        if (model.ArticleFile != null)
        {
            var validation = await _files.ValidateDocumentAsync(model.ArticleFile, 10 * 1024 * 1024);
            if (!validation.IsValid) ModelState.AddModelError(nameof(model.ArticleFile), validation.ErrorMessage ?? "Invalid article file.");
        }
        if (!ModelState.IsValid) return View(model);
        var doi = Normalize(model.Doi); var pmid = Normalize(model.Pmid); var title = model.ArticleTitle.Trim();
        var duplicate = await _context.LiteratureRecords.FirstOrDefaultAsync(x => !x.IsDeleted &&
            ((doi != null && x.Doi == doi) || (pmid != null && x.Pmid == pmid) || x.ArticleTitle == title), ct);
        var userId = _users.GetUserId(User);
        var entity = new LiteratureRecord
        {
            LiteratureNo=ComplianceIdentifier.Create($"LIT-{DateTime.UtcNow.Year}"), SourceDatabase=model.SourceDatabase.Trim(), SearchStrategy=model.SearchStrategy?.Trim(),
            SearchFromDate=model.SearchFromDate, SearchToDate=model.SearchToDate, IdentifiedDate=model.IdentifiedDate.Date, ArticleTitle=title,
            Authors=model.Authors?.Trim(), Journal=model.Journal?.Trim(), PublicationYear=model.PublicationYear, Doi=doi, Pmid=pmid,
            Citation=model.Citation?.Trim(), AbstractText=model.AbstractText?.Trim(), ProductName=model.ProductName?.Trim(), EventTerm=model.EventTerm?.Trim(),
            AssignedReviewerUserId=model.AssignedReviewerUserId, ScreeningDueDate=model.ScreeningDueDate.Date,
            IsDuplicate=duplicate != null, DuplicateOfLiteratureRecordId=duplicate?.Id, ScreeningStatus=duplicate == null ? "Pending" : "Duplicate",
            CreatedBy=userId
        };
        if (model.ArticleFile != null) await SaveFile(entity, model.ArticleFile, ct);
        _context.LiteratureRecords.Add(entity); AddAudit(null, "Literature Created", entity.LiteratureNo, duplicate == null ? null : $"Duplicate of {duplicate.LiteratureNo}", userId);
        await _context.SaveChangesAsync(ct); TempData[duplicate == null ? "SuccessMessage" : "ErrorMessage"] = duplicate == null ? "Literature record created." : $"Record saved and flagged duplicate of {duplicate.LiteratureNo}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Screen(long id, CancellationToken ct)
    {
        var x=await _context.LiteratureRecords.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted,ct); if(x==null)return NotFound();
        if (!CanScreen(x.AssignedReviewerUserId)) return Forbid();
        return View(new LiteratureScreenViewModel{Id=x.Id,LiteratureNo=x.LiteratureNo,ArticleTitle=x.ArticleTitle,IsPotentialSafetyCase=x.IsPotentialSafetyCase,ScreeningDecision=x.ScreeningDecision??"",DecisionReason=x.DecisionReason??""});
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Screen(LiteratureScreenViewModel model, CancellationToken ct)
    {
        if (!new[]{"Include","Exclude"}.Contains(model.ScreeningDecision)) ModelState.AddModelError(nameof(model.ScreeningDecision),"Choose Include or Exclude.");
        if(!ModelState.IsValid)return View(model);
        var x=await _context.LiteratureRecords.FirstOrDefaultAsync(x=>x.Id==model.Id&&!x.IsDeleted,ct); if(x==null)return NotFound();
        if (!CanScreen(x.AssignedReviewerUserId)) return Forbid();
        var userId=_users.GetUserId(User); x.ScreeningDecision=model.ScreeningDecision; x.DecisionReason=model.DecisionReason.Trim();
        x.IsPotentialSafetyCase=model.ScreeningDecision=="Include"&&model.IsPotentialSafetyCase; x.ScreeningStatus="Completed"; x.ReviewedByUserId=userId; x.ReviewedOnUtc=DateTime.UtcNow; x.ModifiedBy=userId; x.ModifiedOnUtc=DateTime.UtcNow;
        AddAudit(x.LinkedPvCaseId,"Literature Screened",x.LiteratureNo,$"{x.ScreeningDecision}: {x.DecisionReason}",userId); await _context.SaveChangesAsync(ct);
        TempData["SuccessMessage"]="Screening decision saved."; return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCase(long id, CancellationToken ct)
    {
        var lit=await _context.LiteratureRecords.FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted,ct); if(lit==null)return NotFound();
        if(lit.LinkedPvCaseId!=null || lit.ScreeningDecision!="Include" || !lit.IsPotentialSafetyCase){TempData["ErrorMessage"]="Only included potential safety records can create a case.";return RedirectToAction(nameof(Index));}
        var userId=_users.GetUserId(User);
        var pvCase=new PvCase{CaseNo=ComplianceIdentifier.Create($"SAFETYORBIT-{DateTime.UtcNow.Year}"),CaseSource="Literature",ReceiptDate=lit.IdentifiedDate.Date,
            InitialProductName=lit.ProductName,InitialEventTerm=lit.EventTerm,Narrative=lit.AbstractText,Remarks=$"Created from {lit.LiteratureNo}. {lit.Citation}",
            IsPatientIdentifiable=false,IsReporterIdentifiable=true,IsSuspectProductAvailable=!string.IsNullOrWhiteSpace(lit.ProductName),IsAdverseEventAvailable=!string.IsNullOrWhiteSpace(lit.EventTerm),
            IsValidCase=false,Status=PvCaseStatus.InvalidFollowUpRequired,CurrentAssignedUserId=userId,CurrentAssignedRole=AppRoles.PvAssociate,
            DueDate=_deadlines.Calculate(lit.IdentifiedDate,false),CreatedBy=userId};
        _context.PvCases.Add(pvCase); await _context.SaveChangesAsync(ct); lit.LinkedPvCaseId=pvCase.Id; lit.ModifiedBy=userId;lit.ModifiedOnUtc=DateTime.UtcNow;
        AddAudit(pvCase.Id,"PV Case Created from Literature",lit.LiteratureNo,pvCase.CaseNo,userId);await _context.SaveChangesAsync(ct);TempData["SuccessMessage"]=$"Case {pvCase.CaseNo} created.";return RedirectToAction(nameof(Index));
    }

    [HttpGet] public async Task<IActionResult> Download(long id,CancellationToken ct){var x=await _context.LiteratureRecords.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted,ct);if(x==null||x.FilePath==null)return NotFound();var path=_files.ResolvePrivateUploadPath(x.FilePath,"literature");if(path==null||!System.IO.File.Exists(path))return NotFound();return File(await System.IO.File.ReadAllBytesAsync(path,ct),x.ContentType??"application/octet-stream",x.OriginalFileName??"article");}
    private async Task LoadReviewers(LiteratureCreateViewModel m){var ids=(await _users.GetUsersInRoleAsync(AppRoles.MedicalReviewer)).Concat(await _users.GetUsersInRoleAsync(AppRoles.PvManager)).Where(x=>x.IsActive).DistinctBy(x=>x.Id);m.ReviewerOptions=ids.Select(x=>new SelectListItem(x.FullName??x.Email,x.Id)).ToList();}
    private bool CanScreen(string? assignedReviewerUserId) => string.Equals(assignedReviewerUserId, _users.GetUserId(User), StringComparison.Ordinal) || User.IsInRole(AppRoles.Admin);
    private async Task SaveFile(LiteratureRecord x,IFormFile file,CancellationToken ct){var v=await _files.ValidateDocumentAsync(file,10*1024*1024);if(!v.IsValid)throw new InvalidOperationException(v.ErrorMessage);var folder=_files.GetPrivateUploadFolder("literature");Directory.CreateDirectory(folder);var stored=$"{Guid.NewGuid():N}{v.Extension}";await using var s=new FileStream(Path.Combine(folder,stored),FileMode.CreateNew);await file.CopyToAsync(s,ct);x.OriginalFileName=v.OriginalFileName;x.StoredFileName=stored;x.FilePath=_files.ToStoredFilePath("literature",stored);x.ContentType=v.ContentType;x.FileSizeBytes=file.Length;}
    private void AddAudit(long? caseId,string action,string no,string? remarks,string? userId)=>_context.AuditTrails.Add(new AuditTrail{PvCaseId=caseId,EntityName="LiteratureRecord",ActionType=action,NewValue=no,Remarks=remarks,PerformedByUserId=userId,PerformedByUserName=User.Identity?.Name,PerformedOnUtc=DateTime.UtcNow,CreatedBy=userId});
    private static string? Normalize(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim().ToLowerInvariant();
}
