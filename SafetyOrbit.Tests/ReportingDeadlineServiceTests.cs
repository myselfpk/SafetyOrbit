using SafetyOrbit.Web.Services.ReportingRules;using SafetyOrbit.Web.Settings;using Microsoft.Extensions.Options;
namespace SafetyOrbit.Tests;
public class ReportingDeadlineServiceTests
{
 [Fact]public void Uses_default_serious_deadline(){var s=Create(new());Assert.Equal(new DateTime(2026,1,16),s.Calculate(new DateTime(2026,1,1),true));}
 [Fact]public void Uses_country_specific_rule_before_wildcard(){var settings=new ReportingRuleSettings{Rules=[new(){Country="*",IsSerious=true,CalendarDays=15},new(){Country="India",IsSerious=true,CalendarDays=7}]};var s=Create(settings);Assert.Equal(new DateTime(2026,1,8),s.Calculate(new DateTime(2026,1,1),true,"India"));}
 [Fact]public void Inactive_rules_are_ignored(){var settings=new ReportingRuleSettings{DefaultNonSeriousCalendarDays=90,Rules=[new(){Country="*",IsSerious=false,CalendarDays=5,IsActive=false}]};Assert.Equal(new DateTime(2026,4,1),Create(settings).Calculate(new DateTime(2026,1,1),false));}
 private static ReportingDeadlineService Create(ReportingRuleSettings x)=>new(Options.Create(x));
}
