namespace SafetyOrbit.Web.Services.ReportingRules;

public interface IReportingDeadlineService
{
    DateTime Calculate(DateTime receiptDate, bool isSerious, string? country = null, string? authority = null);
}
