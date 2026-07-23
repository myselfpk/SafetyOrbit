using System.Security.Cryptography;

namespace SafetyOrbit.Domain.Compliance;

public static class ComplianceIdentifier
{
    public static string Create(string prefix, int randomBytes = 6) =>
        $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(randomBytes))}";
}
