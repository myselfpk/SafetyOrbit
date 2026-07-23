using SafetyOrbit.Web.Models.CaseCompleteReport;

namespace SafetyOrbit.Web.Services.CaseCompleteReport;

public interface ICaseCompleteReportService
{
    Task<CaseCompleteReportViewModel?> GetCaseCompleteReportAsync(long caseId);
}