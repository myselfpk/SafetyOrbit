namespace SafetyOrbit.Web.Services.E2B;

public interface IE2BExportService
{
    Task<byte[]> ExportR3Async(long caseId, CancellationToken cancellationToken = default);
}
