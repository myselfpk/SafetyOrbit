using SafetyOrbit.Infrastructure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SafetyOrbit.Web.Services.Health;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopes;
    public DatabaseHealthCheck(IServiceScopeFactory scopes) => _scopes = scopes;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("SQL Server is reachable.")
                : HealthCheckResult.Unhealthy("SQL Server is not reachable.");
        }
        catch (Exception ex) { return HealthCheckResult.Unhealthy("Database connectivity failed.", ex); }
    }
}
