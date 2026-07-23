using SafetyOrbit.Web.Models.DuplicateCheck;

namespace SafetyOrbit.Web.Services.DuplicateCheck;

public interface IDuplicateCheckService
{
    Task<DuplicateCheckViewModel?> GetDuplicateCheckAsync(long caseId);
    Task<DuplicateCandidateViewModel?> GetDuplicateCandidateAsync(long caseId, long candidateCaseId);
}
