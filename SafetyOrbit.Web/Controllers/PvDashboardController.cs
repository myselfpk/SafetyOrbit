using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Web.Extensions;
using SafetyOrbit.Web.Models.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace SafetyOrbit.Web.Controllers;

[Authorize(Policy = AuthorizationPolicies.AuthenticatedPvUser)]
public class PvDashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public PvDashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var today = DateTime.UtcNow.Date;
        var next7Days = today.AddDays(7);
        var last12MonthsStart = new DateTime(today.Year, today.Month, 1).AddMonths(-11);

        var query = _context.PvCases
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (!User.IsInRole(AppRoles.Admin))
        {
            if (User.IsInRole(AppRoles.PvAssociate))
            {
                var associateStatuses = new[]
                {
                    PvCaseStatus.Draft,
                    PvCaseStatus.DataEntryInProgress,
                    PvCaseStatus.ValidityPending,
                    PvCaseStatus.InvalidFollowUpRequired,
                    PvCaseStatus.DuplicateCheckPending,
                    PvCaseStatus.PvAssociateChecklistPending,
                    PvCaseStatus.ReturnedByPvManager,
                    PvCaseStatus.AdditionalInformationRequired,
                    PvCaseStatus.Reopened,
                    PvCaseStatus.ReturnedToPvAssociate,
                    PvCaseStatus.CaseClosed,
                    PvCaseStatus.CaseFinalized,
                    PvCaseStatus.Submitted
                };

                query = query.Where(x =>
                    x.CurrentAssignedUserId == currentUserId ||
                    (x.CreatedBy == currentUserId && associateStatuses.Contains(x.Status)));
            }
            else if (User.IsInRole(AppRoles.PvManager))
            {
                var managerStatuses = new[]
                {
                    PvCaseStatus.SubmittedToPvManager,
                    PvCaseStatus.PvManagerReviewPending,
                    PvCaseStatus.PvManagerChecklistPending,
                    PvCaseStatus.ResubmittedToPvManager,
                    PvCaseStatus.ReturnedByMedicalReviewer,
                    PvCaseStatus.PvManagerReviewInProgress,
                    PvCaseStatus.ReturnedToPvManager
                };

                query = query.Where(x =>
                    managerStatuses.Contains(x.Status) &&
                    (x.CurrentAssignedUserId == currentUserId ||
                     x.CreatedBy == currentUserId));
            }
            else if (User.IsInRole(AppRoles.MedicalReviewer))
            {
                var medicalReviewerStatuses = new[]
                {
                    PvCaseStatus.ForwardedToMedicalReviewer,
                    PvCaseStatus.MedicalReviewPending,
                    PvCaseStatus.MedicalReviewerChecklistPending,
                    PvCaseStatus.MedicallyApproved,
                    PvCaseStatus.SubmittedToMedicalReviewer,
                    PvCaseStatus.MedicalReviewInProgress
                };

                query = query.Where(x =>
                    medicalReviewerStatuses.Contains(x.Status) &&
                    (x.CurrentAssignedUserId == currentUserId ||
                     x.CreatedBy == currentUserId));
            }
            else
            {
                query = query.Where(x => x.CurrentAssignedUserId == currentUserId || x.CreatedBy == currentUserId);
            }
        }

        var cases = await query
            .Select(x => new
            {
                x.Id,
                x.CaseNo,
                x.InitialProductName,
                x.InitialEventTerm,
                x.IsSerious,
                x.IsValidCase,
                x.ReceiptDate,
                x.DueDate,
                x.Status,
                x.CurrentAssignedRole,
                x.CurrentAssignedUserId,
                x.CreatedOnUtc
            })
            .ToListAsync();

        var assignedUserIds = cases
            .Where(x => !string.IsNullOrWhiteSpace(x.CurrentAssignedUserId))
            .Select(x => x.CurrentAssignedUserId!)
            .Distinct()
            .ToList();

        var users = await _context.Users
            .AsNoTracking()
            .Where(x => assignedUserIds.Contains(x.Id))
            .Select(x => new UserLookupItem
            {
                Id = x.Id,
                UserName = x.UserName,
                Email = x.Email
            })
            .ToListAsync();

        var closedStatuses = new[]
        {
            PvCaseStatus.CaseClosed,
            PvCaseStatus.CaseFinalized,
            PvCaseStatus.Submitted
        };

        var openCases = cases
            .Where(x => !closedStatuses.Contains(x.Status))
            .ToList();

        var totalCount = cases.Count;
        var openCount = openCases.Count;
        var closedCount = cases.Count(x => closedStatuses.Contains(x.Status));
        var seriousCount = openCases.Count(x => x.IsSerious);
        var validCount = openCases.Count(x => x.IsValidCase);
        var invalidCount = openCases.Count(x => !x.IsValidCase);

        var overdueCases = openCases
            .Where(x =>
                x.DueDate.HasValue &&
                x.DueDate.Value.Date < today)
            .OrderBy(x => x.DueDate)
            .Select(x => ToSlaCaseItem(x.Id, x.CaseNo, x.InitialProductName, x.InitialEventTerm, x.IsSerious,
                x.ReceiptDate, x.DueDate, x.Status, x.CurrentAssignedRole, x.CurrentAssignedUserId, users))
            .ToList();

        var dueSoonCases = openCases
            .Where(x =>
                x.DueDate.HasValue &&
                x.DueDate.Value.Date >= today &&
                x.DueDate.Value.Date <= next7Days)
            .OrderBy(x => x.DueDate)
            .Select(x => ToSlaCaseItem(x.Id, x.CaseNo, x.InitialProductName, x.InitialEventTerm, x.IsSerious,
                x.ReceiptDate, x.DueDate, x.Status, x.CurrentAssignedRole, x.CurrentAssignedUserId, users))
            .ToList();

        var statusChart = cases
            .GroupBy(x => x.Status.ToDisplayName())
            .OrderBy(x => x.Key)
            .Select(x => new DashboardChartItemViewModel
            {
                Label = x.Key,
                Count = x.Count()
            })
            .ToList();

        var roleChart = cases
            .GroupBy(x => string.IsNullOrWhiteSpace(x.CurrentAssignedRole) ? "Not Assigned" : x.CurrentAssignedRole)
            .OrderBy(x => x.Key)
            .Select(x => new DashboardChartItemViewModel
            {
                Label = x.Key,
                Count = x.Count()
            })
            .ToList();

        var monthlyTrend = new List<DashboardChartItemViewModel>();

        for (var i = 0; i < 12; i++)
        {
            var monthStart = last12MonthsStart.AddMonths(i);
            var monthEnd = monthStart.AddMonths(1);

            monthlyTrend.Add(new DashboardChartItemViewModel
            {
                Label = monthStart.ToString("MMM-yyyy"),
                Count = cases.Count(x => x.CreatedOnUtc >= monthStart && x.CreatedOnUtc < monthEnd)
            });
        }

        var model = new PvDashboardViewModel
        {
            Cards = new List<DashboardCountCardViewModel>
            {
                new()
                {
                    Title = "Total Cases",
                    Count = totalCount,
                    Description = "All PV cases in system"
                },
                new()
                {
                    Title = "Open Cases",
                    Count = openCount,
                    Description = "Cases not yet closed/finalized"
                },
                new()
                {
                    Title = "Closed Cases",
                    Count = closedCount,
                    Description = "Closed/finalized/submitted cases"
                },
                new()
                {
                    Title = "Serious Cases",
                    Count = seriousCount,
                    Description = "Open cases marked as serious"
                },
                new()
                {
                    Title = "Valid Cases",
                    Count = validCount,
                    Description = "Open cases meeting validity criteria"
                },
                new()
                {
                    Title = "Invalid Cases",
                    Count = invalidCount,
                    Description = "Open cases requiring follow-up or invalid"
                }
            },
            StatusChart = statusChart,
            RoleChart = roleChart,
            MonthlyTrendChart = monthlyTrend,
            OverdueCases = overdueCases.Take(20).ToList(),
            DueSoonCases = dueSoonCases.Take(20).ToList(),
            SeriousOpenCount = openCases.Count(x => x.IsSerious),
            NonSeriousOpenCount = openCases.Count(x => !x.IsSerious),
            DueWithin7DaysCount = dueSoonCases.Count,
            OverdueCount = overdueCases.Count
        };

        return View(model);
    }

    private static SlaCaseItemViewModel ToSlaCaseItem(
    long id,
    string caseNo,
    string? productName,
    string? eventTerm,
    bool isSerious,
    DateTime receiptDate,
    DateTime? dueDate,
    PvCaseStatus status,
    string? assignedRole,
    string? assignedUserId,
    List<UserLookupItem> users)
    {
        string? assignedUserName = null;

        if (!string.IsNullOrWhiteSpace(assignedUserId))
        {
            var user = users.FirstOrDefault(x => x.Id == assignedUserId);
            assignedUserName = user?.Email ?? user?.UserName;
        }

        return new SlaCaseItemViewModel
        {
            Id = id,
            CaseNo = caseNo,
            ProductName = productName,
            EventTerm = eventTerm,
            IsSerious = isSerious,
            ReceiptDate = receiptDate,
            DueDate = dueDate,
            Status = status,
            CurrentAssignedRole = assignedRole,
            CurrentAssignedUserName = assignedUserName
        };
    }
    private sealed class UserLookupItem
    {
        public string Id { get; set; } = string.Empty;

        public string? UserName { get; set; }

        public string? Email { get; set; }
    }
}
