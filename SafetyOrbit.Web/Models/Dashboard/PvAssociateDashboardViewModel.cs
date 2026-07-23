using SafetyOrbit.Web.Models.CaseInbox;

namespace SafetyOrbit.Web.Models.Dashboard;

public class PvAssociateDashboardViewModel
{
    public List<DashboardCountCardViewModel> Cards { get; set; } = new();

    public List<DashboardChartItemViewModel> StatusSummary { get; set; } = new();

    public List<CaseInboxItemViewModel> PendingCases { get; set; } = new();

    public List<CaseInboxItemViewModel> DueSoonCases { get; set; } = new();

    public int TotalCases { get; set; }

    public int QueuePage { get; set; } = 1;

    public int QueuePageSize { get; set; } = 5;

    public int QueueTotalPages { get; set; }

    public int QueueTotalCases { get; set; }

    public int DraftCount { get; set; }

    public int DataEntryCount { get; set; }

    public int ValidityPendingCount { get; set; }

    public int DuplicateCheckPendingCount { get; set; }

    public int ReturnedCount { get; set; }

    public int ClosedCount { get; set; }

    public int OverdueCount { get; set; }

    public int DueWithin7DaysCount { get; set; }
}
