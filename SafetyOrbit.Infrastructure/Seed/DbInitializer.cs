using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Domain.Compliance;
using SafetyOrbit.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SafetyOrbit.Infrastructure.Seed;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await EnsureCanonicalInitialMigrationHistoryAsync(dbContext);
        await dbContext.Database.MigrateAsync();
        await BackfillAuditIntegrityHashesAsync(dbContext);
        await UpgradeLegacyAuditIntegrityHashesAsync(dbContext);
        await VerifyAuditIntegrityAsync(dbContext);
        await SeedBaselineRegulatoryRulesAsync(dbContext);
        await MasterDataSeeder.SeedAsync(dbContext);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        foreach (var role in AppRoles.AllRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = configuration["ApplicationSettings:DefaultAdminEmail"];

        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            throw new InvalidOperationException(
                "Default admin email must be configured before seeding.");
        }

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            var adminPassword = configuration["ApplicationSettings:DefaultAdminPassword"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                throw new InvalidOperationException(
                    "Default admin password must be configured outside source control before initial admin seeding.");
            }

            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "System Administrator",
                Designation = "Administrator",
                Department = "PV"
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
            }
            else
            {
                var errors = string.Join(", ", result.Errors.Select(x => x.Description));
                throw new InvalidOperationException($"Admin user creation failed: {errors}");
            }
        }
    }

    private static async Task EnsureCanonicalInitialMigrationHistoryAsync(ApplicationDbContext db)
    {
        if (!await db.Database.CanConnectAsync()) return;
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NOT NULL
               AND EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260722171830_InitialCreate')
               AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260720181717_InitialCreate')
            INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
            SELECT N'20260720181717_InitialCreate', [ProductVersion]
            FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260722171830_InitialCreate';
            """);
    }

    private static async Task BackfillAuditIntegrityHashesAsync(ApplicationDbContext db)
    {
        var rows = await db.AuditTrails.AsNoTracking().Where(x => x.IntegrityHash == "").ToListAsync();
        foreach (var row in rows)
        {
            var hash = AuditIntegrity.Compute(row);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [AuditTrails] SET [IntegrityHash] = {hash} WHERE [Id] = {row.Id} AND [IntegrityHash] = N''");
        }
    }

    private static async Task VerifyAuditIntegrityAsync(ApplicationDbContext db)
    {
        var rows = await db.AuditTrails.AsNoTracking().ToListAsync();
        var invalid = rows.Where(x => !AuditIntegrity.IsValid(x)).Select(x => x.Id).Take(10).ToArray();
        if (invalid.Length > 0)
            throw new InvalidOperationException($"Audit integrity verification failed for record(s): {string.Join(", ", invalid)}.");
    }

    private static async Task UpgradeLegacyAuditIntegrityHashesAsync(ApplicationDbContext db)
    {
        var rows = await db.AuditTrails.AsNoTracking().Where(x => x.IntegrityHash != "").ToListAsync();
        foreach (var row in rows.Where(x => !AuditIntegrity.IsValid(x) &&
                                            string.Equals(x.IntegrityHash, AuditIntegrity.ComputeLegacyLocalTimeHash(x), StringComparison.OrdinalIgnoreCase)))
        {
            var corrected = AuditIntegrity.Compute(row);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [AuditTrails] SET [IntegrityHash] = {corrected} WHERE [Id] = {row.Id} AND [IntegrityHash] = {row.IntegrityHash}");
        }
    }

    private static async Task SeedBaselineRegulatoryRulesAsync(ApplicationDbContext db)
    {
        if (await db.RegulatoryReportingRules.AnyAsync()) return;
        var now = DateTime.UtcNow;
        db.RegulatoryReportingRules.AddRange(
            new RegulatoryReportingRule
            {
                RuleCode = "GLOBAL-SERIOUS", Version = 1, Name = "Global serious case baseline",
                Country = "*", Authority = "Default", IsSerious = true, SubmissionType = "Initial",
                SubmissionFormat = "E2B(R3)", DueDays = 15, Priority = 900, EffectiveFrom = new DateTime(2000, 1, 1),
                Status = "Active", ChangeReason = "System bootstrap baseline", ApprovedByUserId = "SYSTEM",
                ApprovedOnUtc = now, ApprovalMeaning = "System baseline - replace with approved authority-specific rules", CreatedBy = "SYSTEM"
            },
            new RegulatoryReportingRule
            {
                RuleCode = "GLOBAL-NONSERIOUS", Version = 1, Name = "Global non-serious case baseline",
                Country = "*", Authority = "Default", IsSerious = false, SubmissionType = "Initial",
                SubmissionFormat = "E2B(R3)", DueDays = 90, Priority = 900, EffectiveFrom = new DateTime(2000, 1, 1),
                Status = "Active", ChangeReason = "System bootstrap baseline", ApprovedByUserId = "SYSTEM",
                ApprovedOnUtc = now, ApprovalMeaning = "System baseline - replace with approved authority-specific rules", CreatedBy = "SYSTEM"
            });
        db.AuditTrails.Add(new AuditTrail
        {
            EntityName = "RegulatoryReportingRule", ActionType = "Baseline Rules Seeded",
            NewValue = "GLOBAL-SERIOUS v1; GLOBAL-NONSERIOUS v1",
            Remarks = "System bootstrap defaults; authority-specific controlled rules should supersede them.",
            PerformedByUserId = "SYSTEM", PerformedByUserName = "System", PerformedOnUtc = now, CreatedBy = "SYSTEM"
        });
        await db.SaveChangesAsync();
    }
}
