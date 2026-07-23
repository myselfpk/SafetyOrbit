namespace SafetyOrbit.Web.Settings;

public sealed class ReportingRuleSettings
{
    public int DefaultSeriousCalendarDays { get; set; } = 15;
    public int DefaultNonSeriousCalendarDays { get; set; } = 90;
    public List<ReportingDeadlineRule> Rules { get; set; } = new();
}

public sealed class ReportingDeadlineRule
{
    public string Country { get; set; } = "*";
    public string Authority { get; set; } = "Default";
    public bool? IsSerious { get; set; }
    public int CalendarDays { get; set; }
    public bool IsActive { get; set; } = true;
}
