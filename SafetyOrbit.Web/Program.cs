using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using SafetyOrbit.Infrastructure.Seed;
using SafetyOrbit.Web.Services.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SafetyOrbit.Web.Services.Email;
using SafetyOrbit.Web.Settings;
using SafetyOrbit.Web.Services.SlaAlerts;
using SafetyOrbit.Web.Services.CaseClosure;
using SafetyOrbit.Web.Services.DuplicateCheck;
using SafetyOrbit.Web.Middleware;
using QuestPDF.Infrastructure;
using SafetyOrbit.Web.Services.CaseCompleteReport;
using SafetyOrbit.Web.Services.CaseIntake;
using SafetyOrbit.Web.Services.Workflow;
using SafetyOrbit.Web.Services.SubmissionValidation;
using SafetyOrbit.Web.Services.FileUpload;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.CommandTimeout(120);
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null);
    });
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOnly)));

    options.AddPolicy(AuthorizationPolicies.AdminOrPvManager, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOrPvManager)));

    options.AddPolicy(AuthorizationPolicies.AdminOrPvAssociate, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOrPvAssociate)));

    options.AddPolicy(AuthorizationPolicies.AdminOrPvManagerOrMedicalReviewer, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOrPvManagerOrMedicalReviewer)));

    options.AddPolicy(AuthorizationPolicies.AdminOrPvAssociateOrPvManager, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOrPvAssociateOrPvManager)));

    options.AddPolicy(AuthorizationPolicies.AuthenticatedPvUser, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AuthenticatedPvUser)));

    options.AddPolicy(AuthorizationPolicies.AdminOrMedicalReviewer, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new PermissionAuthorizationRequirement(PermissionActions.AdminOrMedicalReviewer)));
});

builder.Services.AddControllersWithViews();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddHealthChecks()
    .AddCheck<SafetyOrbit.Web.Services.Health.DatabaseHealthCheck>("database", tags: ["ready"]);

builder.Services.AddScoped<ICaseClosureValidationService, CaseClosureValidationService>();

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IAppEmailSender, AppEmailSender>();

builder.Services.Configure<SlaAlertSettings>(
    builder.Configuration.GetSection("SlaAlertSettings"));
builder.Services.Configure<SafetyOrbit.Web.Settings.ReportingRuleSettings>(
    builder.Configuration.GetSection("ReportingRules"));
builder.Services.AddScoped<SafetyOrbit.Web.Services.ReportingRules.IReportingDeadlineService,
    SafetyOrbit.Web.Services.ReportingRules.ReportingDeadlineService>();
builder.Services.AddScoped<SafetyOrbit.Web.Services.ReportingRules.IRegulatoryRulesEngine,
    SafetyOrbit.Web.Services.ReportingRules.RegulatoryRulesEngine>();

builder.Services.AddScoped<ISlaAlertService, SlaAlertService>();

builder.Services.AddHostedService<SlaAlertHostedService>();
builder.Services.AddScoped<IRolePermissionMatrixService, RolePermissionMatrixService>();
builder.Services.AddScoped<ICaseSecurityService, CaseSecurityService>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddScoped<IDuplicateCheckService, DuplicateCheckService>();
builder.Services.AddScoped<ICaseIntakeValidationService, CaseIntakeValidationService>();
builder.Services.AddScoped<ICaseWorkflowTransitionService, CaseWorkflowTransitionService>();
builder.Services.AddScoped<ISubmissionReadinessValidationService, SubmissionReadinessValidationService>();
builder.Services.AddScoped<IFileUploadSecurityService, FileUploadSecurityService>();
builder.Services.AddScoped<SafetyOrbit.Web.Services.E2B.IE2BExportService, SafetyOrbit.Web.Services.E2B.E2BExportService>();
builder.Services.AddScoped<SafetyOrbit.Web.Services.E2B.IE2BExchangeService, SafetyOrbit.Web.Services.E2B.E2BExchangeService>();

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(2);
});

builder.Services.AddScoped<ICaseCompleteReportService, CaseCompleteReportService>();

builder.Services.AddRazorPages();

var app = builder.Build();

await DbInitializer.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

app.UseMiddleware<ForcePasswordChangeMiddleware>();

app.MapRazorPages();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
