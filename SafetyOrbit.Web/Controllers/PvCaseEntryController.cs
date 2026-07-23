using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Web.Models.PvCaseEntry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyOrbit.Web.Services.Security;
using SafetyOrbit.Web.Services.FileUpload;
using SafetyOrbit.Web.Services.ReportingRules;

namespace SafetyOrbit.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AuthenticatedPvUser)]
public class PvCaseEntryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICaseSecurityService _caseSecurityService;
    private readonly IFileUploadSecurityService _fileUploadSecurityService;
    private readonly IReportingDeadlineService _reportingDeadlineService;

    public PvCaseEntryController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    ICaseSecurityService caseSecurityService,
    IFileUploadSecurityService fileUploadSecurityService,
    IReportingDeadlineService reportingDeadlineService)
    {
        _context = context;
        _userManager = userManager;
        _caseSecurityService = caseSecurityService;
        _fileUploadSecurityService = fileUploadSecurityService;
        _reportingDeadlineService = reportingDeadlineService;
    }

    [HttpGet]
    public async Task<IActionResult> Patient(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var entity = await _context.CasePatientDetails
            .FirstOrDefaultAsync(x => x.PvCaseId == caseId && !x.IsDeleted);

        var model = new CasePatientDetailViewModel
        {
            Id = entity?.Id ?? 0,
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
            PatientInitials = entity?.PatientInitials,
            PatientIdentifier = entity?.PatientIdentifier,
            DateOfBirth = entity?.DateOfBirth,
            Age = entity?.Age,
            AgeUnit = entity?.AgeUnit,
            Gender = entity?.Gender,
            WeightKg = entity?.WeightKg,
            HeightCm = entity?.HeightCm,
            IsPregnant = entity?.IsPregnant ?? false,
            PregnancyRemarks = entity?.PregnancyRemarks,
            RelevantMedicalHistory = entity?.RelevantMedicalHistory,
            AllergyHistory = entity?.AllergyHistory,
            OtherPatientInformation = entity?.OtherPatientInformation
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Patient(CasePatientDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = await _context.CasePatientDetails
            .FirstOrDefaultAsync(x => x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            entity = new CasePatientDetail
            {
                PvCaseId = model.PvCaseId,
                CreatedBy = currentUserId,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.CasePatientDetails.Add(entity);
        }
        else
        {
            entity.ModifiedBy = currentUserId;
            entity.ModifiedOnUtc = DateTime.UtcNow;
        }

        entity.PatientInitials = model.PatientInitials?.Trim();
        entity.PatientIdentifier = model.PatientIdentifier?.Trim();
        entity.DateOfBirth = model.DateOfBirth;
        entity.Age = model.Age;
        entity.AgeUnit = model.AgeUnit?.Trim();
        entity.Gender = model.Gender?.Trim();
        entity.WeightKg = model.WeightKg;
        entity.HeightCm = model.HeightCm;
        entity.IsPregnant = model.IsPregnant;
        entity.PregnancyRemarks = model.PregnancyRemarks?.Trim();
        entity.RelevantMedicalHistory = model.RelevantMedicalHistory?.Trim();
        entity.AllergyHistory = model.AllergyHistory?.Trim();
        entity.OtherPatientInformation = model.OtherPatientInformation?.Trim();

        if (!string.IsNullOrWhiteSpace(model.PatientIdentifier))
        {
            pvCase.InitialPatientIdentifier = model.PatientIdentifier.Trim();
            pvCase.IsPatientIdentifiable = true;
        }

        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Patient details saved successfully.";
        return RedirectToAction(nameof(Patient), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> Reporter(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var entity = await _context.CaseReporterDetails
            .FirstOrDefaultAsync(x => x.PvCaseId == caseId && !x.IsDeleted);

        var model = new CaseReporterDetailViewModel
        {
            Id = entity?.Id ?? 0,
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            ReporterName = entity?.ReporterName ?? pvCase.InitialReporterName ?? string.Empty,
            ReporterType = entity?.ReporterType,
            Qualification = entity?.Qualification,
            OrganizationName = entity?.OrganizationName,
            Department = entity?.Department,
            Email = entity?.Email,
            Phone = entity?.Phone,
            Address = entity?.Address,
            City = entity?.City,
            State = entity?.State,
            Country = entity?.Country,
            DateOfReport = entity?.DateOfReport,
            ConsentForFollowUp = entity?.ConsentForFollowUp ?? false,
            ReporterRemarks = entity?.ReporterRemarks,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase)
        };

        await LoadReporterDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reporter(CaseReporterDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        await LoadReporterDropdownsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = await _context.CaseReporterDetails
            .FirstOrDefaultAsync(x => x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            entity = new CaseReporterDetail
            {
                PvCaseId = model.PvCaseId,
                CreatedBy = currentUserId,
                CreatedOnUtc = DateTime.UtcNow
            };

            _context.CaseReporterDetails.Add(entity);
        }
        else
        {
            entity.ModifiedBy = currentUserId;
            entity.ModifiedOnUtc = DateTime.UtcNow;
        }

        entity.ReporterName = model.ReporterName.Trim();
        entity.ReporterType = model.ReporterType?.Trim();
        entity.Qualification = model.Qualification?.Trim();
        entity.OrganizationName = model.OrganizationName?.Trim();
        entity.Department = model.Department?.Trim();
        entity.Email = model.Email?.Trim();
        entity.Phone = model.Phone?.Trim();
        entity.Address = model.Address?.Trim();
        entity.City = model.City?.Trim();
        entity.State = model.State?.Trim();
        entity.Country = model.Country?.Trim();
        entity.DateOfReport = model.DateOfReport;
        entity.ConsentForFollowUp = model.ConsentForFollowUp;
        entity.ReporterRemarks = model.ReporterRemarks?.Trim();

        pvCase.InitialReporterName = model.ReporterName.Trim();
        pvCase.IsReporterIdentifiable = true;

        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Reporter details saved successfully.";
        return RedirectToAction(nameof(Reporter), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> AdverseEvent(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        ViewBag.PvCaseId = caseId;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase);

        var list = await _context.CaseAdverseEventDetails
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted)
            .OrderBy(x => x.EventStartDate)
            .ThenBy(x => x.EventTerm)
            .Select(x => new CaseAdverseEventDetailViewModel
            {
                Id = x.Id,
                PvCaseId = x.PvCaseId,
                CaseNo = pvCase.CaseNo,
                IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
                EventTerm = x.EventTerm,
                MedDraLowestLevelTerm = x.MedDraLowestLevelTerm,
                MedDraPreferredTerm = x.MedDraPreferredTerm,
                MedDraCode = x.MedDraCode,
                MedDraVersion = x.MedDraVersion,
                EventDescription = x.EventDescription,
                EventStartDate = x.EventStartDate,
                EventStopDate = x.EventStopDate,
                IsSerious = x.IsSerious,
                SeriousnessCriteria = x.SeriousnessCriteria,
                Severity = x.Severity,
                Outcome = x.Outcome,
                DeathDate = x.DeathDate,
                CauseOfDeath = x.CauseOfDeath,
                WasHospitalized = x.WasHospitalized,
                HospitalizationDate = x.HospitalizationDate,
                DischargeDate = x.DischargeDate,
                TreatmentGivenForEvent = x.TreatmentGivenForEvent,
                EventRemarks = x.EventRemarks,
                IsActive = x.IsActive
            })
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateAdverseEvent(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        if (_caseSecurityService.IsCaseReadOnly(pvCase))
        {
            TempData["ErrorMessage"] = "This case is read-only. New adverse event cannot be added.";
            return RedirectToAction(nameof(AdverseEvent), new { caseId });
        }

        var model = new CaseAdverseEventDetailViewModel
        {
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
            IsSerious = pvCase.IsSerious
        };

        await LoadAdverseEventDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAdverseEvent(CaseAdverseEventDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        await LoadAdverseEventDropdownsAsync(model);

        if (model.EventStopDate.HasValue &&
            model.EventStartDate.HasValue &&
            model.EventStopDate.Value.Date < model.EventStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.EventStopDate), "Event stop date cannot be before event start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = new CaseAdverseEventDetail
        {
            PvCaseId = model.PvCaseId,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        ApplyAdverseEventModel(entity, model);
        _context.CaseAdverseEventDetails.Add(entity);

        await _context.SaveChangesAsync();
        await RefreshCaseAdverseEventSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Adverse event saved successfully.";
        return RedirectToAction(nameof(AdverseEvent), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> EditAdverseEvent(long id, bool viewOnly = false)
    {
        var entity = await _context.CaseAdverseEventDetails
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Adverse event not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseViewableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var model = ToAdverseEventViewModel(entity, pvCase);
        model.IsReadOnly = viewOnly || _caseSecurityService.IsCaseReadOnly(pvCase);

        await LoadAdverseEventDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAdverseEvent(CaseAdverseEventDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        await LoadAdverseEventDropdownsAsync(model);

        if (model.EventStopDate.HasValue &&
            model.EventStartDate.HasValue &&
            model.EventStopDate.Value.Date < model.EventStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.EventStopDate), "Event stop date cannot be before event start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = await _context.CaseAdverseEventDetails
            .FirstOrDefaultAsync(x => x.Id == model.Id && x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Adverse event not found.";
            return RedirectToAction(nameof(AdverseEvent), new { caseId = model.PvCaseId });
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);

        ApplyAdverseEventModel(entity, model);
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await RefreshCaseAdverseEventSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Adverse event updated successfully.";
        return RedirectToAction(nameof(AdverseEvent), new { caseId = model.PvCaseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdverseEvent(long id, string deleteReason)
    {
        var entity = await _context.CaseAdverseEventDetails
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Adverse event not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseEditableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        if (string.IsNullOrWhiteSpace(deleteReason))
        {
            TempData["ErrorMessage"] = "Delete reason is required.";
            return RedirectToAction(nameof(AdverseEvent), new { caseId = entity.PvCaseId });
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);
        var currentUserName = User.Identity?.Name;
        var deletedData = FormatAdverseEventAuditData(entity);

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        AddDeleteAuditTrail(
            pvCase.Id,
            pvCase.CaseNo,
            "Adverse Event",
            entity.Id,
            deletedData,
            deleteReason,
            currentUserId,
            currentUserName);

        await _context.SaveChangesAsync();
        await RefreshCaseAdverseEventSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Adverse event deleted successfully.";
        return RedirectToAction(nameof(AdverseEvent), new { caseId = entity.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> SuspectProduct(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var isReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase);

        ViewBag.PvCaseId = caseId;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.IsReadOnly = isReadOnly;

        var list = await _context.CaseSuspectProductDetails
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted)
            .OrderBy(x => x.ProductName)
            .ThenBy(x => x.TherapyStartDate)
            .Select(x => new CaseSuspectProductDetailViewModel
            {
                Id = x.Id,
                PvCaseId = x.PvCaseId,
                CaseNo = pvCase.CaseNo,
                IsReadOnly = isReadOnly,
                ProductName = x.ProductName,
                GenericName = x.GenericName,
                WhoDrugCode = x.WhoDrugCode,
                WhoDrugDictionaryVersion = x.WhoDrugDictionaryVersion,
                BatchNo = x.BatchNo,
                ExpiryDate = x.ExpiryDate,
                Dose = x.Dose,
                DoseUnit = x.DoseUnit,
                Route = x.Route,
                Frequency = x.Frequency,
                TherapyStartDate = x.TherapyStartDate,
                TherapyStopDate = x.TherapyStopDate,
                Indication = x.Indication,
                ActionTaken = x.ActionTaken,
                Dechallenge = x.Dechallenge,
                Rechallenge = x.Rechallenge,
                Causality = x.Causality,
                ProductRemarks = x.ProductRemarks,
                IsActive = x.IsActive
            })
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateSuspectProduct(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        if (_caseSecurityService.IsCaseReadOnly(pvCase))
        {
            TempData["ErrorMessage"] = "This case is read-only. New suspect product cannot be added.";
            return RedirectToAction(nameof(SuspectProduct), new { caseId });
        }

        var model = new CaseSuspectProductDetailViewModel
        {
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
            ProductName = pvCase.InitialProductName ?? string.Empty,
            IsActive = true
        };

        await LoadSuspectProductDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSuspectProduct(CaseSuspectProductDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        await LoadSuspectProductDropdownsAsync(model);

        if (model.TherapyStopDate.HasValue &&
            model.TherapyStartDate.HasValue &&
            model.TherapyStopDate.Value.Date < model.TherapyStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.TherapyStopDate), "Stop date cannot be before start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = new CaseSuspectProductDetail
        {
            PvCaseId = model.PvCaseId,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        ApplySuspectProductModel(entity, model);
        _context.CaseSuspectProductDetails.Add(entity);

        await _context.SaveChangesAsync();
        await RefreshCaseSuspectProductSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Suspect product saved successfully.";
        return RedirectToAction(nameof(SuspectProduct), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> EditSuspectProduct(long id, bool viewOnly = false)
    {
        var entity = await _context.CaseSuspectProductDetails
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Suspect product not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseViewableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var model = ToSuspectProductViewModel(entity, pvCase);
        model.IsReadOnly = viewOnly || _caseSecurityService.IsCaseReadOnly(pvCase);

        await LoadSuspectProductDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSuspectProduct(CaseSuspectProductDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        await LoadSuspectProductDropdownsAsync(model);

        if (model.TherapyStopDate.HasValue &&
            model.TherapyStartDate.HasValue &&
            model.TherapyStopDate.Value.Date < model.TherapyStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.TherapyStopDate), "Stop date cannot be before start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = await _context.CaseSuspectProductDetails
            .FirstOrDefaultAsync(x => x.Id == model.Id && x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Suspect product not found.";
            return RedirectToAction(nameof(SuspectProduct), new { caseId = model.PvCaseId });
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);

        ApplySuspectProductModel(entity, model);
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await RefreshCaseSuspectProductSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Suspect product updated successfully.";
        return RedirectToAction(nameof(SuspectProduct), new { caseId = model.PvCaseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSuspectProduct(long id, string deleteReason)
    {
        var entity = await _context.CaseSuspectProductDetails
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Suspect product not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseEditableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        if (string.IsNullOrWhiteSpace(deleteReason))
        {
            TempData["ErrorMessage"] = "Delete reason is required.";
            return RedirectToAction(nameof(SuspectProduct), new { caseId = entity.PvCaseId });
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);
        var currentUserName = User.Identity?.Name;
        var deletedData = FormatSuspectProductAuditData(entity);

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        AddDeleteAuditTrail(
            pvCase.Id,
            pvCase.CaseNo,
            "Suspect Product",
            entity.Id,
            deletedData,
            deleteReason,
            currentUserId,
            currentUserName);

        await _context.SaveChangesAsync();
        await RefreshCaseSuspectProductSummaryAsync(pvCase);
        UpdateCaseValidity(pvCase);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Suspect product deleted successfully.";
        return RedirectToAction(nameof(SuspectProduct), new { caseId = entity.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> ConcomitantMedications(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        ViewBag.PvCaseId = caseId;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase);

        var list = await _context.CaseConcomitantMedications
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted)
            .OrderBy(x => x.MedicationName)
            .Select(x => new CaseConcomitantMedicationViewModel
            {
                Id = x.Id,
                PvCaseId = x.PvCaseId,
                CaseNo = pvCase.CaseNo,
                IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
                MedicationName = x.MedicationName,
                Dose = x.Dose,
                DoseUnit = x.DoseUnit,
                Route = x.Route,
                Frequency = x.Frequency,
                TherapyStartDate = x.TherapyStartDate,
                TherapyStopDate = x.TherapyStopDate,
                Indication = x.Indication,
                IsMedicationForEventTreatment = x.IsMedicationForEventTreatment,
                Remarks = x.Remarks,
                IsActive = x.IsActive
            })
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateConcomitantMedication(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        if (_caseSecurityService.IsCaseReadOnly(pvCase))
        {
            TempData["ErrorMessage"] = "This case is read-only. New medication cannot be added.";
            return RedirectToAction(nameof(ConcomitantMedications), new { caseId });
        }

        var model = new CaseConcomitantMedicationViewModel
        {
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsActive = true,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase)
        };

        await LoadMedicationDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateConcomitantMedication(CaseConcomitantMedicationViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        await LoadMedicationDropdownsAsync(model);

        if (model.TherapyStopDate.HasValue &&
            model.TherapyStartDate.HasValue &&
            model.TherapyStopDate.Value.Date < model.TherapyStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.TherapyStopDate), "Stop date cannot be before start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = new CaseConcomitantMedication
        {
            PvCaseId = model.PvCaseId,
            MedicationName = model.MedicationName.Trim(),
            Dose = model.Dose?.Trim(),
            DoseUnit = model.DoseUnit?.Trim(),
            Route = model.Route?.Trim(),
            Frequency = model.Frequency?.Trim(),
            TherapyStartDate = model.TherapyStartDate,
            TherapyStopDate = model.TherapyStopDate,
            Indication = model.Indication?.Trim(),
            IsMedicationForEventTreatment = model.IsMedicationForEventTreatment,
            Remarks = model.Remarks?.Trim(),
            IsActive = model.IsActive,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        _context.CaseConcomitantMedications.Add(entity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Concomitant medication saved successfully.";
        return RedirectToAction(nameof(ConcomitantMedications), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> EditConcomitantMedication(long id, bool viewOnly = false)
    {
        var entity = await _context.CaseConcomitantMedications
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Concomitant medication not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseViewableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var model = new CaseConcomitantMedicationViewModel
        {
            Id = entity.Id,
            PvCaseId = entity.PvCaseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = viewOnly || _caseSecurityService.IsCaseReadOnly(pvCase),
            MedicationName = entity.MedicationName,
            Dose = entity.Dose,
            DoseUnit = entity.DoseUnit,
            Route = entity.Route,
            Frequency = entity.Frequency,
            TherapyStartDate = entity.TherapyStartDate,
            TherapyStopDate = entity.TherapyStopDate,
            Indication = entity.Indication,
            IsMedicationForEventTreatment = entity.IsMedicationForEventTreatment,
            Remarks = entity.Remarks,
            IsActive = entity.IsActive
        };

        await LoadMedicationDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditConcomitantMedication(CaseConcomitantMedicationViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        await LoadMedicationDropdownsAsync(model);

        if (model.TherapyStopDate.HasValue &&
            model.TherapyStartDate.HasValue &&
            model.TherapyStopDate.Value.Date < model.TherapyStartDate.Value.Date)
        {
            ModelState.AddModelError(nameof(model.TherapyStopDate), "Stop date cannot be before start date.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = await _context.CaseConcomitantMedications
            .FirstOrDefaultAsync(x => x.Id == model.Id && x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Concomitant medication not found.";
            return RedirectToAction(nameof(ConcomitantMedications), new { caseId = model.PvCaseId });
        }

        var currentUserId = _userManager.GetUserId(User);

        entity.MedicationName = model.MedicationName.Trim();
        entity.Dose = model.Dose?.Trim();
        entity.DoseUnit = model.DoseUnit?.Trim();
        entity.Route = model.Route?.Trim();
        entity.Frequency = model.Frequency?.Trim();
        entity.TherapyStartDate = model.TherapyStartDate;
        entity.TherapyStopDate = model.TherapyStopDate;
        entity.Indication = model.Indication?.Trim();
        entity.IsMedicationForEventTreatment = model.IsMedicationForEventTreatment;
        entity.Remarks = model.Remarks?.Trim();
        entity.IsActive = model.IsActive;
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Concomitant medication updated successfully.";
        return RedirectToAction(nameof(ConcomitantMedications), new { caseId = model.PvCaseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConcomitantMedication(long id, string deleteReason)
    {
        var entity = await _context.CaseConcomitantMedications
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Concomitant medication not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseEditableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        if (string.IsNullOrWhiteSpace(deleteReason))
        {
            TempData["ErrorMessage"] = "Delete reason is required.";
            return RedirectToAction(nameof(ConcomitantMedications), new { caseId = entity.PvCaseId });
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);
        var currentUserName = User.Identity?.Name;
        var deletedData = FormatConcomitantMedicationAuditData(entity);

        entity.IsDeleted = true;
        entity.IsActive = false;
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        AddDeleteAuditTrail(
            pvCase.Id,
            pvCase.CaseNo,
            "Concomitant Medication",
            entity.Id,
            deletedData,
            deleteReason,
            currentUserId,
            currentUserName);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Concomitant medication deleted successfully.";
        return RedirectToAction(nameof(ConcomitantMedications), new { caseId = entity.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> LabDetails(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);
       

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        ViewBag.PvCaseId = caseId;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase);

        var list = await _context.CaseLabDetails
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted)
            .OrderBy(x => x.TestDate)
            .Select(x => new CaseLabDetailViewModel
            {
                Id = x.Id,
                PvCaseId = x.PvCaseId,
                CaseNo = pvCase.CaseNo,
                IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
                TestName = x.TestName,
                TestDate = x.TestDate,
                TestResult = x.TestResult,
                Unit = x.Unit,
                NormalRange = x.NormalRange,
                ClinicalSignificance = x.ClinicalSignificance,
                Remarks = x.Remarks,
                IsActive = x.IsActive
            })
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateLabDetail(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        if (_caseSecurityService.IsCaseReadOnly(pvCase))
        {
            TempData["ErrorMessage"] = "This case is read-only. New lab detail cannot be added.";
            return RedirectToAction(nameof(LabDetails), new { caseId });
        }

        return View(new CaseLabDetailViewModel
        {
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsActive = true,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLabDetail(CaseLabDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var currentUserId = _userManager.GetUserId(User);

        var entity = new CaseLabDetail
        {
            PvCaseId = model.PvCaseId,
            TestName = model.TestName.Trim(),
            TestDate = model.TestDate,
            TestResult = model.TestResult?.Trim(),
            Unit = model.Unit?.Trim(),
            NormalRange = model.NormalRange?.Trim(),
            ClinicalSignificance = model.ClinicalSignificance?.Trim(),
            Remarks = model.Remarks?.Trim(),
            IsActive = model.IsActive,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        _context.CaseLabDetails.Add(entity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Lab detail saved successfully.";
        return RedirectToAction(nameof(LabDetails), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> EditLabDetail(long id)
    {
        var entity = await _context.CaseLabDetails
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Lab detail not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!await EnsureCaseViewableAsync(entity.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(entity.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var model = new CaseLabDetailViewModel
        {
            Id = entity.Id,
            PvCaseId = entity.PvCaseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase),
            TestName = entity.TestName,
            TestDate = entity.TestDate,
            TestResult = entity.TestResult,
            Unit = entity.Unit,
            NormalRange = entity.NormalRange,
            ClinicalSignificance = entity.ClinicalSignificance,
            Remarks = entity.Remarks,
            IsActive = entity.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLabDetail(CaseLabDetailViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = await _context.CaseLabDetails
            .FirstOrDefaultAsync(x => x.Id == model.Id && x.PvCaseId == model.PvCaseId && !x.IsDeleted);

        if (entity == null)
        {
            TempData["ErrorMessage"] = "Lab detail not found.";
            return RedirectToAction(nameof(LabDetails), new { caseId = model.PvCaseId });
        }

        var currentUserId = _userManager.GetUserId(User);

        entity.TestName = model.TestName.Trim();
        entity.TestDate = model.TestDate;
        entity.TestResult = model.TestResult?.Trim();
        entity.Unit = model.Unit?.Trim();
        entity.NormalRange = model.NormalRange?.Trim();
        entity.ClinicalSignificance = model.ClinicalSignificance?.Trim();
        entity.Remarks = model.Remarks?.Trim();
        entity.IsActive = model.IsActive;
        entity.ModifiedBy = currentUserId;
        entity.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Lab detail updated successfully.";
        return RedirectToAction(nameof(LabDetails), new { caseId = model.PvCaseId });
    }

    [HttpGet]
    public async Task<IActionResult> Attachments(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        ViewBag.PvCaseId = caseId;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase);

        var list = await _context.CaseAttachments
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted)
            .OrderByDescending(x => x.UploadedOnUtc)
            .Select(x => new CaseAttachmentViewModel
            {
                Id = x.Id,
                PvCaseId = x.PvCaseId,
                CaseNo = pvCase.CaseNo,
                AttachmentType = x.AttachmentType,
                OriginalFileName = x.OriginalFileName,
                StoredFileName = x.StoredFileName,
                FilePath = x.FilePath,
                ContentType = x.ContentType,
                FileSizeBytes = x.FileSizeBytes,
                Description = x.Description,
                UploadedOnUtc = x.UploadedOnUtc
            })
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> UploadAttachment(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        var pvCase = await GetCaseAsync(caseId);


        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        if (_caseSecurityService.IsCaseReadOnly(pvCase))
        {
            TempData["ErrorMessage"] = "This case is read-only. Attachment upload is not allowed.";
            return RedirectToAction(nameof(Attachments), new { caseId });
        }

        return View(new CaseAttachmentUploadViewModel
        {
            PvCaseId = caseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAttachment(CaseAttachmentUploadViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        const long maxFileSize = 10 * 1024 * 1024;
        var fileValidation = await _fileUploadSecurityService.ValidateDocumentAsync(model.File, maxFileSize);

        if (!fileValidation.IsValid)
        {
            ModelState.AddModelError(nameof(model.File), fileValidation.ErrorMessage ?? "Invalid file.");
            return View(model);
        }

        var uploadedFile = model.File!;

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "PvCase");
        }

        var uploadFolder = _fileUploadSecurityService.GetPrivateUploadFolder("pvcases", model.PvCaseId.ToString());

        if (!Directory.Exists(uploadFolder))
        {
            Directory.CreateDirectory(uploadFolder);
        }

        var storedFileName = await GenerateAttachmentFileNameAsync(
            model.PvCaseId,
            pvCase.CaseNo,
            fileValidation.Extension,
            uploadFolder);
        var physicalPath = Path.Combine(uploadFolder, storedFileName);

        await using (var stream = new FileStream(physicalPath, FileMode.Create))
        {
            await uploadedFile.CopyToAsync(stream);
        }

        var relativePath = _fileUploadSecurityService.ToStoredFilePath("pvcases", model.PvCaseId.ToString(), storedFileName);
        var currentUserId = _userManager.GetUserId(User) ?? string.Empty;

        var entity = new CaseAttachment
        {
            PvCaseId = model.PvCaseId,
            AttachmentType = model.AttachmentType.Trim(),
            OriginalFileName = fileValidation.OriginalFileName,
            StoredFileName = storedFileName,
            FilePath = relativePath,
            ContentType = fileValidation.ContentType,
            FileSizeBytes = uploadedFile.Length,
            Description = model.Description?.Trim(),
            UploadedByUserId = currentUserId,
            UploadedOnUtc = DateTime.UtcNow,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        _context.CaseAttachments.Add(entity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Attachment uploaded successfully.";
        return RedirectToAction(nameof(Attachments), new { caseId = model.PvCaseId });
    }
    [HttpGet]
    public async Task<IActionResult> DownloadAttachment(long id)
    {
        var attachment = await _context.CaseAttachments
            .Include(x => x.PvCase)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (attachment == null)
        {
            TempData["ErrorMessage"] = "Attachment not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);

        if (!_caseSecurityService.CanViewCase(attachment.PvCase, User, currentUserId))
        {
            TempData["ErrorMessage"] = "You are not allowed to download this attachment.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var physicalPath = _fileUploadSecurityService.ResolvePrivateUploadPath(attachment.FilePath);

        if (physicalPath == null)
        {
            TempData["ErrorMessage"] = "Attachment file not found on server.";
            return RedirectToAction(nameof(Attachments), new { caseId = attachment.PvCaseId });
        }

        var bytes = await System.IO.File.ReadAllBytesAsync(physicalPath);

        return File(bytes, attachment.ContentType, attachment.OriginalFileName);
    }

    [HttpGet]
    public async Task<IActionResult> Narrative(long caseId)
    {
        if (!await EnsureCaseViewableAsync(caseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        ViewBag.PvCaseId = pvCase.Id;
        ViewBag.CaseNo = pvCase.CaseNo;
        ViewBag.ActiveTab = "Narrative";
        ViewBag.IsReadOnly = false;

        var model = new CaseNarrativeViewModel
        {
            PvCaseId = pvCase.Id,
            CaseNo = pvCase.CaseNo,
            InitialNarrative = pvCase.Narrative,
            CaseNarrativeHtml = HtmlSanitizer.Sanitize(pvCase.CaseNarrativeHtml),
            IsReadOnly = _caseSecurityService.IsCaseReadOnly(pvCase)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Narrative(CaseNarrativeViewModel model)
    {
        if (!await EnsureCaseEditableAsync(model.PvCaseId))
        {
            return RedirectToAction("Index", "CaseInbox");
        }

        var pvCase = await GetCaseAsync(model.PvCaseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction("Index", "CaseInbox");
        }

        var currentUserId = _userManager.GetUserId(User);

        pvCase.CaseNarrativeHtml = HtmlSanitizer.Sanitize(model.CaseNarrativeHtml);
        pvCase.ModifiedBy = currentUserId;
        pvCase.ModifiedOnUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Narrative saved successfully.";

        return RedirectToAction(nameof(Narrative), new { caseId = model.PvCaseId });
    }

    private async Task<PvCase?> GetCaseAsync(long caseId)
    {
        return await _context.PvCases
            .FirstOrDefaultAsync(x => x.Id == caseId && !x.IsDeleted);
    }

    private void UpdateCaseValidity(PvCase pvCase)
    {
        pvCase.IsValidCase =
            pvCase.IsPatientIdentifiable &&
            pvCase.IsReporterIdentifiable &&
            pvCase.IsSuspectProductAvailable &&
            pvCase.IsAdverseEventAvailable;

        if (!pvCase.IsValidCase)
        {
            pvCase.Status = PvCaseStatus.InvalidFollowUpRequired;
        }
        else if (pvCase.Status == PvCaseStatus.InvalidFollowUpRequired ||
                 pvCase.Status == PvCaseStatus.DataEntryInProgress ||
                 pvCase.Status == PvCaseStatus.ValidityPending)
        {
            pvCase.Status = PvCaseStatus.DuplicateCheckPending;
        }

        pvCase.ModifiedOnUtc = DateTime.UtcNow;
    }

    private async Task<string> GenerateAttachmentFileNameAsync(
        long caseId,
        string caseNo,
        string extension,
        string uploadFolder)
    {
        var safeCaseNo = SanitizeFileNamePart(caseNo);
        var prefix = safeCaseNo.StartsWith("SafetyOrbit", StringComparison.OrdinalIgnoreCase) ? string.Empty : "SafetyOrbit_";
        await Task.CompletedTask;
        return $"{prefix}{safeCaseNo}_ATT_{Guid.NewGuid():N}{extension}";
    }

    private static string SanitizeFileNamePart(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var cleaned = new string(value
            .Trim()
            .Select(ch => invalidChars.Contains(ch) || char.IsWhiteSpace(ch) ? '_' : ch)
            .ToArray());

        return string.IsNullOrWhiteSpace(cleaned)
            ? "CASE"
            : cleaned;
    }

    private async Task LoadReporterDropdownsAsync(CaseReporterDetailViewModel model)
    {
        model.ReporterTypeOptions = await GetCommonMasterOptionsAsync(CommonMasterType.ReporterType);
    }

    private async Task LoadAdverseEventDropdownsAsync(CaseAdverseEventDetailViewModel model)
    {
        model.SeriousnessCriteriaOptions = await GetCommonMasterOptionsAsync(CommonMasterType.SeriousnessCriteria);
        model.OutcomeOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Outcome);
    }

    private static CaseAdverseEventDetailViewModel ToAdverseEventViewModel(
        CaseAdverseEventDetail entity,
        PvCase pvCase)
    {
        return new CaseAdverseEventDetailViewModel
        {
            Id = entity.Id,
            PvCaseId = entity.PvCaseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = false,
            EventTerm = entity.EventTerm,
            MedDraLowestLevelTerm = entity.MedDraLowestLevelTerm,
            MedDraPreferredTerm = entity.MedDraPreferredTerm,
            MedDraCode = entity.MedDraCode,
            MedDraVersion = entity.MedDraVersion,
            EventDescription = entity.EventDescription,
            EventStartDate = entity.EventStartDate,
            EventStopDate = entity.EventStopDate,
            IsSerious = entity.IsSerious,
            SeriousnessCriteria = entity.SeriousnessCriteria,
            Severity = entity.Severity,
            Outcome = entity.Outcome,
            DeathDate = entity.DeathDate,
            CauseOfDeath = entity.CauseOfDeath,
            WasHospitalized = entity.WasHospitalized,
            HospitalizationDate = entity.HospitalizationDate,
            DischargeDate = entity.DischargeDate,
            TreatmentGivenForEvent = entity.TreatmentGivenForEvent,
            EventRemarks = entity.EventRemarks,
            IsActive = entity.IsActive
        };
    }

    private static void ApplyAdverseEventModel(
        CaseAdverseEventDetail entity,
        CaseAdverseEventDetailViewModel model)
    {
        entity.EventTerm = model.EventTerm.Trim();
        entity.MedDraLowestLevelTerm = model.MedDraLowestLevelTerm?.Trim();
        entity.MedDraPreferredTerm = model.MedDraPreferredTerm?.Trim();
        entity.MedDraCode = model.MedDraCode?.Trim();
        entity.MedDraVersion = model.MedDraVersion?.Trim();
        entity.EventDescription = model.EventDescription?.Trim();
        entity.EventStartDate = model.EventStartDate;
        entity.EventStopDate = model.EventStopDate;
        entity.IsSerious = model.IsSerious;
        entity.SeriousnessCriteria = model.SeriousnessCriteria?.Trim();
        entity.Severity = model.Severity?.Trim();
        entity.Outcome = model.Outcome?.Trim();
        entity.DeathDate = model.DeathDate;
        entity.CauseOfDeath = model.CauseOfDeath?.Trim();
        entity.WasHospitalized = model.WasHospitalized;
        entity.HospitalizationDate = model.HospitalizationDate;
        entity.DischargeDate = model.DischargeDate;
        entity.TreatmentGivenForEvent = model.TreatmentGivenForEvent?.Trim();
        entity.EventRemarks = model.EventRemarks?.Trim();
        entity.IsActive = model.IsActive;
    }

    private async Task RefreshCaseAdverseEventSummaryAsync(PvCase pvCase)
    {
        var events = await _context.CaseAdverseEventDetails
            .Where(x => x.PvCaseId == pvCase.Id && !x.IsDeleted)
            .OrderBy(x => x.EventStartDate)
            .ThenBy(x => x.EventTerm)
            .ToListAsync();

        pvCase.IsAdverseEventAvailable = events.Any();
        pvCase.InitialEventTerm = events.FirstOrDefault()?.EventTerm;
        pvCase.IsSerious = events.Any(x => x.IsSerious);
        pvCase.DueDate = events.Any()
            ? _reportingDeadlineService.Calculate(pvCase.ReceiptDate, pvCase.IsSerious)
            : null;
    }

    private async Task LoadSuspectProductDropdownsAsync(CaseSuspectProductDetailViewModel model)
    {
        model.ProductOptions = await _context.ProductMasters
            .Where(x => x.IsActive && !x.IsDeleted)
            .OrderBy(x => x.ProductName)
            .Select(x => new SelectListItem
            {
                Value = x.ProductName,
                Text = x.ProductName
            })
            .ToListAsync();

        model.RouteOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Route);
        model.FrequencyOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Frequency);
        model.CausalityOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Causality);
    }

    private static CaseSuspectProductDetailViewModel ToSuspectProductViewModel(
        CaseSuspectProductDetail entity,
        PvCase pvCase)
    {
        return new CaseSuspectProductDetailViewModel
        {
            Id = entity.Id,
            PvCaseId = entity.PvCaseId,
            CaseNo = pvCase.CaseNo,
            IsReadOnly = false,
            ProductName = entity.ProductName,
            GenericName = entity.GenericName,
            WhoDrugCode = entity.WhoDrugCode,
            WhoDrugDictionaryVersion = entity.WhoDrugDictionaryVersion,
            BatchNo = entity.BatchNo,
            ExpiryDate = entity.ExpiryDate,
            Dose = entity.Dose,
            DoseUnit = entity.DoseUnit,
            Route = entity.Route,
            Frequency = entity.Frequency,
            TherapyStartDate = entity.TherapyStartDate,
            TherapyStopDate = entity.TherapyStopDate,
            Indication = entity.Indication,
            ActionTaken = entity.ActionTaken,
            Dechallenge = entity.Dechallenge,
            Rechallenge = entity.Rechallenge,
            Causality = entity.Causality,
            ProductRemarks = entity.ProductRemarks,
            IsActive = entity.IsActive
        };
    }

    private static void ApplySuspectProductModel(
        CaseSuspectProductDetail entity,
        CaseSuspectProductDetailViewModel model)
    {
        entity.ProductName = model.ProductName.Trim();
        entity.GenericName = model.GenericName?.Trim();
        entity.WhoDrugCode = model.WhoDrugCode?.Trim();
        entity.WhoDrugDictionaryVersion = model.WhoDrugDictionaryVersion?.Trim();
        entity.BatchNo = model.BatchNo?.Trim();
        entity.ExpiryDate = model.ExpiryDate;
        entity.Dose = model.Dose?.Trim();
        entity.DoseUnit = model.DoseUnit?.Trim();
        entity.Route = model.Route?.Trim();
        entity.Frequency = model.Frequency?.Trim();
        entity.TherapyStartDate = model.TherapyStartDate;
        entity.TherapyStopDate = model.TherapyStopDate;
        entity.Indication = model.Indication?.Trim();
        entity.ActionTaken = model.ActionTaken?.Trim();
        entity.Dechallenge = model.Dechallenge?.Trim();
        entity.Rechallenge = model.Rechallenge?.Trim();
        entity.Causality = model.Causality?.Trim();
        entity.ProductRemarks = model.ProductRemarks?.Trim();
        entity.IsActive = model.IsActive;
    }

    private async Task RefreshCaseSuspectProductSummaryAsync(PvCase pvCase)
    {
        var products = await _context.CaseSuspectProductDetails
            .Where(x => x.PvCaseId == pvCase.Id && !x.IsDeleted)
            .OrderBy(x => x.CreatedOnUtc)
            .ThenBy(x => x.Id)
            .ToListAsync();

        pvCase.IsSuspectProductAvailable = products.Any();
        pvCase.InitialProductName = products.FirstOrDefault()?.ProductName;
    }

    private async Task LoadMedicationDropdownsAsync(CaseConcomitantMedicationViewModel model)
    {
        model.RouteOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Route);
        model.FrequencyOptions = await GetCommonMasterOptionsAsync(CommonMasterType.Frequency);
    }

    private async Task<List<SelectListItem>> GetCommonMasterOptionsAsync(CommonMasterType masterType)
    {
        return await _context.CommonMasterOptions
            .Where(x => x.MasterType == masterType && x.IsActive && !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new SelectListItem
            {
                Value = x.Name,
                Text = x.Name
            })
            .ToListAsync();
    }
    private async Task<bool> EnsureCaseEditableAsync(long caseId)
    {
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return false;
        }

        var currentUserId = _userManager.GetUserId(User);

        if (!_caseSecurityService.CanEditCase(pvCase, User, currentUserId))
        {
            AddSecurityAudit(
                pvCase.Id,
                pvCase.CaseNo,
                "Unauthorized Edit Attempt",
                "User attempted to edit a restricted or closed/finalized case.");

            await _context.SaveChangesAsync();

            TempData["ErrorMessage"] = "You are not allowed to edit this case, or the case is already closed/finalized.";
            return false;
        }

        return true;
    }

    private async Task<bool> EnsureCaseViewableAsync(long caseId)
    {
        var pvCase = await GetCaseAsync(caseId);

        if (pvCase == null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return false;
        }

        var currentUserId = _userManager.GetUserId(User);

        if (!_caseSecurityService.CanViewCase(pvCase, User, currentUserId))
        {
            AddSecurityAudit(
                pvCase.Id,
                pvCase.CaseNo,
                "Unauthorized View Attempt",
                "User attempted to view a restricted case.");

            await _context.SaveChangesAsync();

            TempData["ErrorMessage"] = "You are not allowed to view this case.";
            return false;
        }

        return true;
    }
    private void AddSecurityAudit(
    long? pvCaseId,
    string? caseNo,
    string actionType,
    string remarks)
    {
        var currentUserId = _userManager.GetUserId(User);
        var currentUserName = User.Identity?.Name;

        var audit = new AuditTrail
        {
            PvCaseId = pvCaseId,
            CaseNo = caseNo,
            EntityName = "Security",
            EntityId = pvCaseId,
            ActionType = actionType,
            FieldName = "Access",
            OldValue = null,
            NewValue = null,
            Remarks = remarks,
            PerformedByUserId = currentUserId,
            PerformedByUserName = currentUserName,
            PerformedOnUtc = DateTime.UtcNow,
            CreatedBy = currentUserId,
            CreatedOnUtc = DateTime.UtcNow
        };

        _context.AuditTrails.Add(audit);
    }

    private void AddDeleteAuditTrail(
        long pvCaseId,
        string? caseNo,
        string entityName,
        long entityId,
        string deletedData,
        string deleteReason,
        string? currentUserId,
        string? currentUserName)
    {
        var now = DateTime.UtcNow;

        _context.AuditTrails.Add(new AuditTrail
        {
            PvCaseId = pvCaseId,
            CaseNo = caseNo,
            EntityName = entityName,
            EntityId = entityId,
            ActionType = "Delete",
            FieldName = "Record",
            OldValue = deletedData,
            NewValue = "Deleted",
            Remarks = $"Delete reason: {deleteReason.Trim()}",
            PerformedByUserId = currentUserId,
            PerformedByUserName = currentUserName,
            PerformedOnUtc = now,
            CreatedBy = currentUserId,
            CreatedOnUtc = now
        });
    }

    private static string FormatAdverseEventAuditData(CaseAdverseEventDetail entity)
    {
        return string.Join("; ", new[]
        {
            $"Event Term: {Value(entity.EventTerm)}",
            $"Event Description: {Value(entity.EventDescription)}",
            $"Start Date: {DateValue(entity.EventStartDate)}",
            $"Stop Date: {DateValue(entity.EventStopDate)}",
            $"Serious: {BoolValue(entity.IsSerious)}",
            $"Criteria: {Value(entity.SeriousnessCriteria)}",
            $"Severity: {Value(entity.Severity)}",
            $"Outcome: {Value(entity.Outcome)}",
            $"Death Date: {DateValue(entity.DeathDate)}",
            $"Cause of Death: {Value(entity.CauseOfDeath)}",
            $"Hospitalized: {BoolValue(entity.WasHospitalized)}",
            $"Hospitalization Date: {DateValue(entity.HospitalizationDate)}",
            $"Discharge Date: {DateValue(entity.DischargeDate)}",
            $"Treatment Given: {Value(entity.TreatmentGivenForEvent)}",
            $"Remarks: {Value(entity.EventRemarks)}",
            $"Status: {(entity.IsActive ? "Active" : "Inactive")}"
        });
    }

    private static string FormatSuspectProductAuditData(CaseSuspectProductDetail entity)
    {
        return string.Join("; ", new[]
        {
            $"Product Name: {Value(entity.ProductName)}",
            $"Generic Name: {Value(entity.GenericName)}",
            $"Batch No: {Value(entity.BatchNo)}",
            $"Expiry Date: {DateValue(entity.ExpiryDate)}",
            $"Dose: {Value(entity.Dose)}",
            $"Dose Unit: {Value(entity.DoseUnit)}",
            $"Route: {Value(entity.Route)}",
            $"Frequency: {Value(entity.Frequency)}",
            $"Start Date: {DateValue(entity.TherapyStartDate)}",
            $"Stop Date: {DateValue(entity.TherapyStopDate)}",
            $"Indication: {Value(entity.Indication)}",
            $"Action Taken: {Value(entity.ActionTaken)}",
            $"Dechallenge: {Value(entity.Dechallenge)}",
            $"Rechallenge: {Value(entity.Rechallenge)}",
            $"Causality: {Value(entity.Causality)}",
            $"Remarks: {Value(entity.ProductRemarks)}",
            $"Status: {(entity.IsActive ? "Active" : "Inactive")}"
        });
    }

    private static string FormatConcomitantMedicationAuditData(CaseConcomitantMedication entity)
    {
        return string.Join("; ", new[]
        {
            $"Medication Name: {Value(entity.MedicationName)}",
            $"Dose: {Value(entity.Dose)}",
            $"Dose Unit: {Value(entity.DoseUnit)}",
            $"Route: {Value(entity.Route)}",
            $"Frequency: {Value(entity.Frequency)}",
            $"Start Date: {DateValue(entity.TherapyStartDate)}",
            $"Stop Date: {DateValue(entity.TherapyStopDate)}",
            $"Indication: {Value(entity.Indication)}",
            $"For AE Treatment: {BoolValue(entity.IsMedicationForEventTreatment)}",
            $"Remarks: {Value(entity.Remarks)}",
            $"Status: {(entity.IsActive ? "Active" : "Inactive")}"
        });
    }

    private static string Value(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();
    }

    private static string DateValue(DateTime? value)
    {
        return value.HasValue ? value.Value.ToString("dd-MMM-yyyy") : "-";
    }

    private static string BoolValue(bool value)
    {
        return value ? "Yes" : "No";
    }


}
