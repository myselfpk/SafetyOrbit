using SafetyOrbit.Domain.Entities;

namespace SafetyOrbit.Web.Services.E2B;

public interface IE2BExchangeService
{
    E2BMessageParseResult Parse(string xml);
    Task<E2BTransmission> QueueOutboundAsync(long caseId, long? submissionId, string? userId, CancellationToken cancellationToken = default);
    Task<E2BTransmission> RecordInboundAsync(string xml, string? userId, CancellationToken cancellationToken = default);
}
