using System.Text;
using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Web.Models.E2B;
using SafetyOrbit.Web.Services.E2B;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOrPvManagerOrMedicalReviewer)]
public sealed class E2BExchangeController : Controller
{
    private const int MaxXmlBytes = 5 * 1024 * 1024;
    private readonly ApplicationDbContext _context;
    private readonly IE2BExchangeService _exchange;
    private readonly UserManager<ApplicationUser> _userManager;

    public E2BExchangeController(ApplicationDbContext context, IE2BExchangeService exchange, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _exchange = exchange;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var items = await _context.E2BTransmissions.AsNoTracking().Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.CreatedOnUtc).Take(250)
            .Select(x => new E2BTransmissionItemViewModel
            {
                Id = x.Id, MessageId = x.MessageId, Direction = x.Direction, MessageType = x.MessageType,
                Status = x.Status, CaseNo = x.PvCase == null ? null : x.PvCase.CaseNo,
                CreatedOnUtc = x.CreatedOnUtc, ValidationErrors = x.ValidationErrors,
                AcknowledgementCode = x.AcknowledgementCode
            }).ToListAsync(cancellationToken);
        return View(new E2BExchangeViewModel { Items = items });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Queue(long caseId, long? submissionId, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        try
        {
            var transmission = await _exchange.QueueOutboundAsync(caseId, submissionId, userId, cancellationToken);
            AddAudit(transmission.PvCaseId, "E2B Outbound Queued", transmission.MessageId, userId);
            await _context.SaveChangesAsync(cancellationToken);
            TempData["SuccessMessage"] = $"E2B message {transmission.MessageId} queued.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or DbUpdateException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Import() => View(new E2BImportViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(E2BImportViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        if (model.XmlFile.Length == 0 || model.XmlFile.Length > MaxXmlBytes ||
            !Path.GetExtension(model.XmlFile.FileName).Equals(".xml", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.XmlFile), "Select an XML file up to 5 MB.");
            return View(model);
        }

        string xml;
        using (var reader = new StreamReader(model.XmlFile.OpenReadStream(), Encoding.UTF8, true))
            xml = await reader.ReadToEndAsync(cancellationToken);

        var userId = _userManager.GetUserId(User);
        E2BTransmission transmission;
        try
        {
            transmission = await _exchange.RecordInboundAsync(xml, userId, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(model.XmlFile), ex.Message);
            return View(model);
        }
        if (transmission.IsDuplicateImport)
        {
            TempData["SuccessMessage"] = $"Message {transmission.MessageId} was already imported; no duplicate was created.";
            return RedirectToAction(nameof(Index));
        }
        AddAudit(transmission.PvCaseId, $"E2B {transmission.MessageType} Imported", transmission.MessageId, userId);
        await _context.SaveChangesAsync(cancellationToken);
        TempData[transmission.Status == "ValidationFailed" ? "ErrorMessage" : "SuccessMessage"] =
            transmission.Status == "ValidationFailed" ? transmission.ValidationErrors : $"{transmission.MessageType} {transmission.MessageId} imported.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Download(long id, CancellationToken cancellationToken)
    {
        var item = await _context.E2BTransmissions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (item == null) return NotFound();
        return File(Encoding.UTF8.GetBytes(item.PayloadXml), "application/xml", $"{item.MessageId}.xml");
    }

    private void AddAudit(long? caseId, string action, string messageId, string? userId) => _context.AuditTrails.Add(new AuditTrail
    {
        PvCaseId = caseId, EntityName = "E2BTransmission", ActionType = action,
        NewValue = messageId, Remarks = $"E2B exchange message: {messageId}",
        PerformedByUserId = userId, PerformedByUserName = User.Identity?.Name,
        PerformedOnUtc = DateTime.UtcNow, CreatedBy = userId
    });
}
