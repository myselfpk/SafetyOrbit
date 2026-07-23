using System.Security.Cryptography;
using System.Text;
using SafetyOrbit.Domain.Entities;

namespace SafetyOrbit.Domain.Compliance;

public static class AuditIntegrity
{
    public static string Compute(AuditTrail x)
    {
        var performedOnUtc = x.PerformedOnUtc.Kind == DateTimeKind.Utc
            ? x.PerformedOnUtc
            : DateTime.SpecifyKind(x.PerformedOnUtc, DateTimeKind.Utc);
        var canonical = string.Join("|", x.PvCaseId, x.CaseNo, x.EntityName, x.EntityId, x.ActionType,
            x.FieldName, x.OldValue, x.NewValue, x.Remarks, x.PerformedByUserId, x.PerformedByUserName,
            performedOnUtc.ToString("O"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    public static string ComputeLegacyLocalTimeHash(AuditTrail x)
    {
        var canonical = string.Join("|", x.PvCaseId, x.CaseNo, x.EntityName, x.EntityId, x.ActionType,
            x.FieldName, x.OldValue, x.NewValue, x.Remarks, x.PerformedByUserId, x.PerformedByUserName,
            x.PerformedOnUtc.ToUniversalTime().ToString("O"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    public static bool IsValid(AuditTrail x) =>
        !string.IsNullOrWhiteSpace(x.IntegrityHash) &&
        string.Equals(x.IntegrityHash, Compute(x), StringComparison.OrdinalIgnoreCase);
}
