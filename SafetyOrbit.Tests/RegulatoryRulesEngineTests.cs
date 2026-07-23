using SafetyOrbit.Web.Services.ReportingRules;

namespace SafetyOrbit.Tests;

public sealed class RegulatoryRulesEngineTests
{
    [Fact]
    public void Calendar_day_rule_uses_direct_date_addition()
    {
        var due = RegulatoryRulesEngine.CalculateDueDate(new DateTime(2026, 7, 23), 15, false);
        Assert.Equal(new DateTime(2026, 8, 7), due);
    }

    [Fact]
    public void Working_day_rule_skips_weekends_and_holidays()
    {
        var holidays = new HashSet<DateTime> { new(2026, 7, 27) };
        var due = RegulatoryRulesEngine.CalculateDueDate(new DateTime(2026, 7, 23), 3, true, holidays);
        Assert.Equal(new DateTime(2026, 7, 29), due);
    }

    [Fact]
    public void Zero_day_rule_is_due_on_receipt_date()
    {
        var due = RegulatoryRulesEngine.CalculateDueDate(new DateTime(2026, 7, 23, 18, 30, 0), 0, true);
        Assert.Equal(new DateTime(2026, 7, 23), due);
    }
}
