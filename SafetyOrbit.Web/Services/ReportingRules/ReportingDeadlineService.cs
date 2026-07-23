using SafetyOrbit.Web.Settings;
using Microsoft.Extensions.Options;

namespace SafetyOrbit.Web.Services.ReportingRules;

public sealed class ReportingDeadlineService : IReportingDeadlineService
{
    private readonly ReportingRuleSettings _settings;

    public ReportingDeadlineService(IOptions<ReportingRuleSettings> settings) => _settings = settings.Value;

    public DateTime Calculate(DateTime receiptDate, bool isSerious, string? country = null, string? authority = null)
    {
        var matchingRule = _settings.Rules
            .Where(x => x.IsActive && x.CalendarDays > 0 && (x.IsSerious == null || x.IsSerious == isSerious))
            .Where(x => x.Country == "*" || string.Equals(x.Country, country, StringComparison.OrdinalIgnoreCase))
            .Where(x => string.Equals(x.Authority, "Default", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(x.Authority, authority, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Country != "*")
            .ThenByDescending(x => !string.Equals(x.Authority, "Default", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();

        var days = matchingRule?.CalendarDays ??
                   (isSerious ? _settings.DefaultSeriousCalendarDays : _settings.DefaultNonSeriousCalendarDays);
        return receiptDate.Date.AddDays(days);
    }
}
