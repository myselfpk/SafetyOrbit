using SafetyOrbit.Domain.Compliance;
using SafetyOrbit.Domain.Entities;

namespace SafetyOrbit.Tests;

public class ComplianceHardeningTests
{
    [Fact]
    public void Generated_identifiers_are_unique_under_parallel_load()
    {
        var values = ParallelEnumerable.Range(0, 10_000)
            .Select(_ => ComplianceIdentifier.Create("TEST"))
            .ToArray();
        Assert.Equal(values.Length, values.Distinct().Count());
    }

    [Fact]
    public void Audit_hash_detects_a_material_change()
    {
        var audit = new AuditTrail { EntityName = "Case", ActionType = "Created", NewValue = "A", PerformedOnUtc = DateTime.UtcNow };
        audit.IntegrityHash = AuditIntegrity.Compute(audit);
        Assert.True(AuditIntegrity.IsValid(audit));
        audit.NewValue = "B";
        Assert.False(AuditIntegrity.IsValid(audit));
    }
}
