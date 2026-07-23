using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Domain.Compliance;
using SafetyOrbit.Domain.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace SafetyOrbit.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<PvCase> PvCases => Set<PvCase>();
    public DbSet<CaseComment> CaseComments => Set<CaseComment>();
    public DbSet<ChecklistMaster> ChecklistMasters => Set<ChecklistMaster>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<CaseChecklistResponse> CaseChecklistResponses => Set<CaseChecklistResponse>();
    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();
    public DbSet<ProductMaster> ProductMasters => Set<ProductMaster>();
    public DbSet<SponsorMaster> SponsorMasters => Set<SponsorMaster>();
    public DbSet<StudyMaster> StudyMasters => Set<StudyMaster>();
    public DbSet<CommonMasterOption> CommonMasterOptions => Set<CommonMasterOption>();
    public DbSet<CasePatientDetail> CasePatientDetails => Set<CasePatientDetail>();
    public DbSet<CaseReporterDetail> CaseReporterDetails => Set<CaseReporterDetail>();
    public DbSet<CaseAdverseEventDetail> CaseAdverseEventDetails => Set<CaseAdverseEventDetail>();
    public DbSet<CaseSuspectProductDetail> CaseSuspectProductDetails => Set<CaseSuspectProductDetail>();
    public DbSet<CaseConcomitantMedication> CaseConcomitantMedications => Set<CaseConcomitantMedication>();
    public DbSet<CaseLabDetail> CaseLabDetails => Set<CaseLabDetail>();
    public DbSet<CaseAttachment> CaseAttachments => Set<CaseAttachment>();
    public DbSet<CaseDuplicateAssessment> CaseDuplicateAssessments => Set<CaseDuplicateAssessment>();
    public DbSet<CaseFollowUp> CaseFollowUps => Set<CaseFollowUp>();
    public DbSet<CaseRegulatorySubmission> CaseRegulatorySubmissions => Set<CaseRegulatorySubmission>();
    public DbSet<E2BTransmission> E2BTransmissions => Set<E2BTransmission>();
    public DbSet<LiteratureRecord> LiteratureRecords => Set<LiteratureRecord>();
    public DbSet<ReconciliationBatch> ReconciliationBatches => Set<ReconciliationBatch>();
    public DbSet<ReconciliationItem> ReconciliationItems => Set<ReconciliationItem>();
    public DbSet<AggregateSafetyReport> AggregateSafetyReports => Set<AggregateSafetyReport>();
    public DbSet<SafetySignal> SafetySignals => Set<SafetySignal>();
    public DbSet<SignalEvidence> SignalEvidence => Set<SignalEvidence>();
    public DbSet<RegulatoryReportingRule> RegulatoryReportingRules => Set<RegulatoryReportingRule>();
    public DbSet<RegulatoryHoliday> RegulatoryHolidays => Set<RegulatoryHoliday>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareComplianceEntries();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepareComplianceEntries();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void PrepareComplianceEntries()
    {
        foreach (var entry in ChangeTracker.Entries<AuditTrail>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Audit trail records are immutable.");
            if (entry.State == EntityState.Added)
            {
                var x = entry.Entity;
                x.IntegrityHash = AuditIntegrity.Compute(x);
            }
        }

        RejectChangesAfterApproval<AggregateSafetyReport>(x => x.Property(nameof(AggregateSafetyReport.Status)).OriginalValue?.ToString() == "Approved");
        RejectChangesAfterApproval<ReconciliationBatch>(x => x.Property(nameof(ReconciliationBatch.Status)).OriginalValue?.ToString() == "Approved");
        RejectChangesAfterApproval<SafetySignal>(x => x.Property(nameof(SafetySignal.Status)).OriginalValue?.ToString() == "Closed");
    }

    private void RejectChangesAfterApproval<TEntity>(Func<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<TEntity>, bool> wasApproved)
        where TEntity : class
    {
        if (ChangeTracker.Entries<TEntity>().Any(x =>
                (x.State is EntityState.Modified or EntityState.Deleted) && wasApproved(x)))
            throw new InvalidOperationException($"Approved {typeof(TEntity).Name} records are immutable.");
    }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PvCase>(entity =>
        {
            entity.ToTable("PvCases");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CaseNo)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.CaseNo)
                .IsUnique();

            entity.HasIndex(x => new { x.IsDeleted, x.Status });
            entity.HasIndex(x => new { x.IsDeleted, x.CurrentAssignedRole });
            entity.HasIndex(x => new { x.IsDeleted, x.DueDate });
            entity.HasIndex(x => new { x.IsDeleted, x.CreatedOnUtc });

            entity.Property(x => x.Status)
                .HasConversion(
                    status => ToStatusLabel(status),
                    label => FromStatusLabel(label))
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.CaseSource)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.InitialReporterName)
                .HasMaxLength(200);

            entity.Property(x => x.InitialPatientIdentifier)
                .HasMaxLength(100);

            entity.Property(x => x.InitialProductName)
                .HasMaxLength(200);

            entity.Property(x => x.InitialEventTerm)
                .HasMaxLength(250);

            entity.Property(x => x.CurrentAssignedRole)
                .HasMaxLength(100);

            entity.Property(x => x.Narrative)
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.CaseNarrativeHtml)
                .HasColumnType("nvarchar(max)");
        });

        builder.Entity<CaseComment>(entity =>
        {
            entity.ToTable("CaseComments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CommentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.CommentText)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(x => x.CommentedByRole)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChecklistMaster>(entity =>
        {
            entity.ToTable("ChecklistMasters");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ChecklistName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.ApplicableRole)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ApplicableStage)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.VersionNo)
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Entity<ChecklistItem>(entity =>
        {
            entity.ToTable("ChecklistItems");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ItemText)
                .HasMaxLength(500)
                .IsRequired();

            entity.HasOne(x => x.ChecklistMaster)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.ChecklistMasterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CaseChecklistResponse>(entity =>
        {
            entity.ToTable("CaseChecklistResponses");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.RoleName)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ChecklistItem)
                .WithMany()
                .HasForeignKey(x => x.ChecklistItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditTrail>(entity =>
        {
            entity.ToTable("AuditTrails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CaseNo)
                .HasMaxLength(100);

            entity.Property(x => x.EntityName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.ActionType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.FieldName)
                .HasMaxLength(150);

            entity.Property(x => x.OldValue)
                .HasMaxLength(4000);

            entity.Property(x => x.NewValue)
                .HasMaxLength(4000);

            entity.Property(x => x.Remarks)
                .HasMaxLength(4000);

            entity.Property(x => x.PerformedByUserId)
                .HasMaxLength(450);

            entity.Property(x => x.PerformedByUserName)
                .HasMaxLength(250);

            entity.Property(x => x.IntegrityHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(x => x.PvCaseId);
            entity.HasIndex(x => x.CaseNo);
            entity.HasIndex(x => x.PerformedOnUtc);
        });

        builder.Entity<ProductMaster>(entity =>
        {
            entity.ToTable("ProductMasters");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ProductName)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.GenericName)
                .HasMaxLength(250);

            entity.Property(x => x.ProductCode)
                .HasMaxLength(50);

            entity.Property(x => x.ProductType)
                .HasMaxLength(100);

            entity.Property(x => x.Strength)
                .HasMaxLength(100);

            entity.Property(x => x.DosageForm)
                .HasMaxLength(100);

            entity.Property(x => x.ManufacturerName)
                .HasMaxLength(250);

            entity.Property(x => x.MarketingAuthorizationHolder)
                .HasMaxLength(250);

            entity.Property(x => x.Remarks)
                .HasMaxLength(1000);

            entity.HasIndex(x => x.ProductName);
        });

        builder.Entity<SponsorMaster>(entity =>
        {
            entity.ToTable("SponsorMasters");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.SponsorName)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.SponsorCode)
                .HasMaxLength(50);

            entity.Property(x => x.ContactPerson)
                .HasMaxLength(150);

            entity.Property(x => x.ContactEmail)
                .HasMaxLength(150);

            entity.Property(x => x.ContactPhone)
                .HasMaxLength(30);

            entity.Property(x => x.Address)
                .HasMaxLength(1000);

            entity.Property(x => x.Remarks)
                .HasMaxLength(1000);

            entity.HasIndex(x => x.SponsorName);
        });

        builder.Entity<StudyMaster>(entity =>
        {
            entity.ToTable("StudyMasters");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.StudyTitle)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.ProtocolNo)
                .HasMaxLength(150);

            entity.Property(x => x.StudyCode)
                .HasMaxLength(100);

            entity.Property(x => x.Indication)
                .HasMaxLength(250);

            entity.Property(x => x.StudyType)
                .HasMaxLength(150);

            entity.Property(x => x.Remarks)
                .HasMaxLength(1000);

            entity.HasOne(x => x.SponsorMaster)
                .WithMany()
                .HasForeignKey(x => x.SponsorMasterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CommonMasterOption>(entity =>
        {
            entity.ToTable("CommonMasterOptions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Code)
                .HasMaxLength(100);

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.HasIndex(x => new { x.MasterType, x.Name });
        });

        builder.Entity<CasePatientDetail>(entity =>
        {
            entity.ToTable("CasePatientDetails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.PatientInitials).HasMaxLength(20);
            entity.Property(x => x.PatientIdentifier).HasMaxLength(100);
            entity.Property(x => x.AgeUnit).HasMaxLength(20);
            entity.Property(x => x.Gender).HasMaxLength(30);
            entity.Property(x => x.WeightKg).HasPrecision(19, 3);
            entity.Property(x => x.HeightCm).HasPrecision(18, 2);

            entity.Property(x => x.RelevantMedicalHistory).HasMaxLength(2000);
            entity.Property(x => x.AllergyHistory).HasMaxLength(1000);
            entity.Property(x => x.PregnancyRemarks).HasMaxLength(1000);
            entity.Property(x => x.OtherPatientInformation).HasMaxLength(2000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseReporterDetail>(entity =>
        {
            entity.ToTable("CaseReporterDetails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ReporterName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ReporterType).HasMaxLength(100);
            entity.Property(x => x.Qualification).HasMaxLength(100);
            entity.Property(x => x.OrganizationName).HasMaxLength(250);
            entity.Property(x => x.Department).HasMaxLength(150);
            entity.Property(x => x.Email).HasMaxLength(150);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Address).HasMaxLength(1000);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.State).HasMaxLength(100);
            entity.Property(x => x.Country).HasMaxLength(100);
            entity.Property(x => x.ReporterRemarks).HasMaxLength(1000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseAdverseEventDetail>(entity =>
        {
            entity.ToTable("CaseAdverseEventDetails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventTerm).HasMaxLength(250).IsRequired();
            entity.Property(x => x.MedDraLowestLevelTerm).HasMaxLength(250);
            entity.Property(x => x.MedDraPreferredTerm).HasMaxLength(250);
            entity.Property(x => x.MedDraCode).HasMaxLength(50);
            entity.Property(x => x.MedDraVersion).HasMaxLength(30);
            entity.Property(x => x.EventDescription).HasMaxLength(3000);
            entity.Property(x => x.SeriousnessCriteria).HasMaxLength(250);
            entity.Property(x => x.Severity).HasMaxLength(100);
            entity.Property(x => x.Outcome).HasMaxLength(100);
            entity.Property(x => x.CauseOfDeath).HasMaxLength(1000);
            entity.Property(x => x.TreatmentGivenForEvent).HasMaxLength(2000);
            entity.Property(x => x.EventRemarks).HasMaxLength(2000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseSuspectProductDetail>(entity =>
        {
            entity.ToTable("CaseSuspectProductDetails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ProductName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.GenericName).HasMaxLength(250);
            entity.Property(x => x.WhoDrugCode).HasMaxLength(100);
            entity.Property(x => x.WhoDrugDictionaryVersion).HasMaxLength(30);
            entity.Property(x => x.BatchNo).HasMaxLength(100);
            entity.Property(x => x.Dose).HasMaxLength(100);
            entity.Property(x => x.DoseUnit).HasMaxLength(50);
            entity.Property(x => x.Route).HasMaxLength(100);
            entity.Property(x => x.Frequency).HasMaxLength(100);
            entity.Property(x => x.Indication).HasMaxLength(250);
            entity.Property(x => x.ActionTaken).HasMaxLength(150);
            entity.Property(x => x.Dechallenge).HasMaxLength(150);
            entity.Property(x => x.Rechallenge).HasMaxLength(150);
            entity.Property(x => x.Causality).HasMaxLength(150);
            entity.Property(x => x.ProductRemarks).HasMaxLength(2000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseConcomitantMedication>(entity =>
        {
            entity.ToTable("CaseConcomitantMedications");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.MedicationName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Dose).HasMaxLength(100);
            entity.Property(x => x.DoseUnit).HasMaxLength(50);
            entity.Property(x => x.Route).HasMaxLength(100);
            entity.Property(x => x.Frequency).HasMaxLength(100);
            entity.Property(x => x.Indication).HasMaxLength(250);
            entity.Property(x => x.Remarks).HasMaxLength(1000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseLabDetail>(entity =>
        {
            entity.ToTable("CaseLabDetails");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.TestName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.TestResult).HasMaxLength(250);
            entity.Property(x => x.Unit).HasMaxLength(50);
            entity.Property(x => x.NormalRange).HasMaxLength(100);
            entity.Property(x => x.ClinicalSignificance).HasMaxLength(1000);
            entity.Property(x => x.Remarks).HasMaxLength(1000);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseAttachment>(entity =>
        {
            entity.ToTable("CaseAttachments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.AttachmentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
        });

        builder.Entity<CaseDuplicateAssessment>(entity =>
        {
            entity.ToTable("CaseDuplicateAssessments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.MatchReasons)
                .HasMaxLength(2000);

            entity.Property(x => x.DecisionRemarks)
                .HasMaxLength(2000);

            entity.Property(x => x.AssessedByUserId)
                .HasMaxLength(450);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.PotentialDuplicatePvCase)
                .WithMany()
                .HasForeignKey(x => x.PotentialDuplicatePvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
            entity.HasIndex(x => x.PotentialDuplicatePvCaseId);
        });

        builder.Entity<CaseFollowUp>(entity =>
        {
            entity.ToTable("CaseFollowUps");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.FollowUpNo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Source)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ReceivedFrom)
                .HasMaxLength(250);

            entity.Property(x => x.Description)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(x => x.AdditionalInformation)
                .HasMaxLength(4000);

            entity.Property(x => x.ProcessedRemarks)
                .HasMaxLength(4000);

            entity.Property(x => x.ProcessedByUserId)
                .HasMaxLength(450);

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
            entity.HasIndex(x => x.FollowUpNo);
            entity.HasIndex(x => x.ReceiptDate);
            entity.HasIndex(x => x.IsProcessed);
        });

        builder.Entity<CaseRegulatorySubmission>(entity =>
        {
            entity.ToTable("CaseRegulatorySubmissions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.SubmissionNo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.SubmissionType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.RecipientAuthority)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.SubmissionFormat)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ReferenceNo)
                .HasMaxLength(200);

            entity.Property(x => x.SubmittedByUserId)
                .HasMaxLength(450);

            entity.Property(x => x.SignedByUserId).HasMaxLength(450);
            entity.Property(x => x.SignedByUserName).HasMaxLength(250);
            entity.Property(x => x.SignatureMeaning).HasMaxLength(250);
            entity.Property(x => x.SignatureRecordHash).HasMaxLength(64);
            entity.Property(x => x.SignatureIpAddress).HasMaxLength(64);

            entity.Property(x => x.AcknowledgementRemarks)
                .HasMaxLength(4000);

            entity.Property(x => x.Remarks)
                .HasMaxLength(4000);

            entity.Property(x => x.OriginalFileName)
                .HasMaxLength(255);

            entity.Property(x => x.StoredFileName)
                .HasMaxLength(255);

            entity.Property(x => x.FilePath)
                .HasMaxLength(1000);

            entity.Property(x => x.ContentType)
                .HasMaxLength(200);

            entity.Property(x => x.RegulatoryRuleSnapshotJson).HasColumnType("nvarchar(max)");
            entity.HasOne(x => x.RegulatoryReportingRule).WithMany().HasForeignKey(x => x.RegulatoryReportingRuleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PvCaseId, x.RegulatoryReportingRuleId }).IsUnique().HasFilter("[RegulatoryReportingRuleId] IS NOT NULL AND [IsDeleted] = 0");

            entity.HasOne(x => x.PvCase)
                .WithMany()
                .HasForeignKey(x => x.PvCaseId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PvCaseId);
            entity.HasIndex(x => x.SubmissionNo);
            entity.HasIndex(x => x.SubmissionStatus);
            entity.HasIndex(x => x.DueDate);
            entity.HasIndex(x => x.SubmittedDate);
        });

        builder.Entity<E2BTransmission>(entity =>
        {
            entity.ToTable("E2BTransmissions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MessageId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Direction).HasMaxLength(20).IsRequired();
            entity.Property(x => x.MessageType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PayloadHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.PayloadXml).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.AcknowledgementCode).HasMaxLength(50);
            entity.Property(x => x.AcknowledgementMessage).HasMaxLength(2000);
            entity.Property(x => x.ValidationErrors).HasMaxLength(4000);
            entity.HasIndex(x => x.MessageId).IsUnique();
            entity.HasIndex(x => new { x.Direction, x.Status, x.QueuedOnUtc });
            entity.HasOne(x => x.PvCase).WithMany().HasForeignKey(x => x.PvCaseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CaseRegulatorySubmission).WithMany().HasForeignKey(x => x.CaseRegulatorySubmissionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LiteratureRecord>(entity =>
        {
            entity.ToTable("LiteratureRecords"); entity.HasKey(x => x.Id);
            entity.Property(x => x.LiteratureNo).HasMaxLength(50).IsRequired();
            entity.Property(x => x.SourceDatabase).HasMaxLength(100).IsRequired();
            entity.Property(x => x.SearchStrategy).HasMaxLength(4000);
            entity.Property(x => x.ArticleTitle).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Authors).HasMaxLength(2000); entity.Property(x => x.Journal).HasMaxLength(500);
            entity.Property(x => x.Doi).HasMaxLength(200); entity.Property(x => x.Pmid).HasMaxLength(50);
            entity.Property(x => x.Citation).HasMaxLength(2000); entity.Property(x => x.AbstractText).HasMaxLength(8000);
            entity.Property(x => x.ProductName).HasMaxLength(250); entity.Property(x => x.EventTerm).HasMaxLength(250);
            entity.Property(x => x.ScreeningStatus).HasMaxLength(30).IsRequired(); entity.Property(x => x.ScreeningDecision).HasMaxLength(30);
            entity.Property(x => x.DecisionReason).HasMaxLength(2000); entity.Property(x => x.AssignedReviewerUserId).HasMaxLength(450);
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(450); entity.Property(x => x.OriginalFileName).HasMaxLength(255);
            entity.Property(x => x.StoredFileName).HasMaxLength(255); entity.Property(x => x.FilePath).HasMaxLength(1000);
            entity.Property(x => x.ContentType).HasMaxLength(200);
            entity.HasIndex(x => x.LiteratureNo).IsUnique(); entity.HasIndex(x => x.Doi); entity.HasIndex(x => x.Pmid);
            entity.HasIndex(x => new { x.ScreeningStatus, x.ScreeningDueDate });
            entity.HasOne(x => x.LinkedPvCase).WithMany().HasForeignKey(x => x.LinkedPvCaseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.DuplicateOfLiteratureRecord).WithMany().HasForeignKey(x => x.DuplicateOfLiteratureRecordId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ReconciliationBatch>(e =>
        {
            e.ToTable("ReconciliationBatches"); e.HasKey(x=>x.Id); e.Property(x=>x.BatchNo).HasMaxLength(50).IsRequired();
            e.Property(x=>x.PartnerName).HasMaxLength(250).IsRequired(); e.Property(x=>x.SourceType).HasMaxLength(100).IsRequired();
            e.Property(x=>x.Status).HasMaxLength(30).IsRequired(); e.Property(x=>x.AssignedReviewerUserId).HasMaxLength(450);
            e.Property(x=>x.ApprovedByUserId).HasMaxLength(450); e.Property(x=>x.ApprovalMeaning).HasMaxLength(250);
            e.Property(x=>x.ApprovalHash).HasMaxLength(64); e.Property(x=>x.Remarks).HasMaxLength(2000); e.HasIndex(x=>x.BatchNo).IsUnique();
            e.HasIndex(x=>new{x.Status,x.DueDate});
        });
        builder.Entity<ReconciliationItem>(e =>
        {
            e.ToTable("ReconciliationItems");e.HasKey(x=>x.Id);e.Property(x=>x.PartnerCaseNo).HasMaxLength(100).IsRequired();
            e.Property(x=>x.PartnerProduct).HasMaxLength(250);e.Property(x=>x.PartnerEvent).HasMaxLength(250);e.Property(x=>x.MatchStatus).HasMaxLength(30).IsRequired();
            e.Property(x=>x.DiscrepancyDetails).HasMaxLength(2000);e.Property(x=>x.ResolutionStatus).HasMaxLength(30);e.Property(x=>x.ResolutionReason).HasMaxLength(2000);
            e.Property(x=>x.CorrectiveAction).HasMaxLength(2000);e.Property(x=>x.ResolvedByUserId).HasMaxLength(450);
            e.HasOne(x=>x.ReconciliationBatch).WithMany(x=>x.Items).HasForeignKey(x=>x.ReconciliationBatchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x=>x.PvCase).WithMany().HasForeignKey(x=>x.PvCaseId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x=>new{x.ReconciliationBatchId,x.PartnerCaseNo}).IsUnique();e.HasIndex(x=>new{x.ReconciliationBatchId,x.MatchStatus});
        });
        builder.Entity<AggregateSafetyReport>(e =>
        {
            e.ToTable("AggregateSafetyReports");e.HasKey(x=>x.Id);e.Property(x=>x.ReportNo).HasMaxLength(50).IsRequired();
            e.Property(x=>x.ReportType).HasMaxLength(30).IsRequired();e.Property(x=>x.Title).HasMaxLength(500).IsRequired();
            e.Property(x=>x.ProductName).HasMaxLength(250);e.Property(x=>x.Status).HasMaxLength(30).IsRequired();
            e.Property(x=>x.SnapshotJson).HasColumnType("nvarchar(max)").IsRequired();e.Property(x=>x.ExecutiveSummary).HasMaxLength(8000);
            e.Property(x=>x.BenefitRiskConclusion).HasMaxLength(8000);e.Property(x=>x.SafetyActions).HasMaxLength(4000);
            e.Property(x=>x.GeneratedByUserId).HasMaxLength(450);e.Property(x=>x.ApprovedByUserId).HasMaxLength(450);
            e.Property(x=>x.ApprovalMeaning).HasMaxLength(250);e.Property(x=>x.ApprovalHash).HasMaxLength(64);
            e.HasIndex(x=>x.ReportNo).IsUnique();e.HasIndex(x=>new{x.ReportType,x.Status,x.PeriodTo});
        });
        builder.Entity<SafetySignal>(e=>
        {
            e.ToTable("SafetySignals");e.HasKey(x=>x.Id);e.Property(x=>x.SignalNo).HasMaxLength(50).IsRequired();e.Property(x=>x.Title).HasMaxLength(500).IsRequired();
            e.Property(x=>x.ProductName).HasMaxLength(250).IsRequired();e.Property(x=>x.EventTerm).HasMaxLength(250).IsRequired();e.Property(x=>x.Source).HasMaxLength(100).IsRequired();
            e.Property(x=>x.Prr).HasPrecision(18,4);e.Property(x=>x.Ror).HasPrecision(18,4);e.Property(x=>x.Status).HasMaxLength(30).IsRequired();e.Property(x=>x.Priority).HasMaxLength(20).IsRequired();
            e.Property(x=>x.OwnerUserId).HasMaxLength(450);e.Property(x=>x.ValidationConclusion).HasMaxLength(4000);e.Property(x=>x.Assessment).HasMaxLength(8000);
            e.Property(x=>x.BenefitRiskImpact).HasMaxLength(4000);e.Property(x=>x.RecommendedAction).HasMaxLength(4000);e.Property(x=>x.FinalDecision).HasMaxLength(2000);
            e.Property(x=>x.ApprovedByUserId).HasMaxLength(450);e.Property(x=>x.ApprovalMeaning).HasMaxLength(250);e.Property(x=>x.ApprovalHash).HasMaxLength(64);
            e.HasIndex(x=>x.SignalNo).IsUnique();e.HasIndex(x=>new{x.Status,x.Priority,x.DueDate});e.HasIndex(x=>new{x.ProductName,x.EventTerm});
        });
        builder.Entity<SignalEvidence>(e=>
        {
            e.ToTable("SignalEvidence");e.HasKey(x=>x.Id);e.Property(x=>x.EvidenceType).HasMaxLength(50).IsRequired();e.Property(x=>x.Reference).HasMaxLength(500).IsRequired();e.Property(x=>x.Summary).HasMaxLength(4000);
            e.HasOne(x=>x.SafetySignal).WithMany(x=>x.Evidence).HasForeignKey(x=>x.SafetySignalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x=>x.PvCase).WithMany().HasForeignKey(x=>x.PvCaseId).OnDelete(DeleteBehavior.Restrict);e.HasIndex(x=>new{x.SafetySignalId,x.PvCaseId});
        });
        builder.Entity<RegulatoryReportingRule>(e =>
        {
            e.ToTable("RegulatoryReportingRules"); e.HasKey(x => x.Id);
            e.Property(x => x.RuleCode).HasMaxLength(50).IsRequired(); e.Property(x => x.Name).HasMaxLength(250).IsRequired();
            e.Property(x => x.Country).HasMaxLength(100).IsRequired(); e.Property(x => x.Authority).HasMaxLength(200).IsRequired();
            e.Property(x => x.ProductName).HasMaxLength(250); e.Property(x => x.CaseSource).HasMaxLength(100);
            e.Property(x => x.SubmissionType).HasMaxLength(100).IsRequired(); e.Property(x => x.SubmissionFormat).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(30).IsRequired(); e.Property(x => x.ChangeReason).HasMaxLength(2000);
            e.Property(x => x.SubmittedForApprovalByUserId).HasMaxLength(450); e.Property(x => x.ApprovedByUserId).HasMaxLength(450);
            e.Property(x => x.ApprovalMeaning).HasMaxLength(250);
            e.HasIndex(x => new { x.RuleCode, x.Version }).IsUnique();
            e.HasIndex(x => new { x.Status, x.EffectiveFrom, x.EffectiveTo });
            e.HasIndex(x => new { x.Country, x.Authority, x.IsSerious });
        });
        builder.Entity<RegulatoryHoliday>(e =>
        {
            e.ToTable("RegulatoryHolidays"); e.HasKey(x => x.Id);
            e.Property(x => x.Country).HasMaxLength(100).IsRequired(); e.Property(x => x.Name).HasMaxLength(250).IsRequired();
            e.HasIndex(x => new { x.Country, x.HolidayDate }).IsUnique().HasFilter("[IsDeleted] = 0");
        });
    }

    private static string ToStatusLabel(PvCaseStatus status)
    {
        return status switch
        {
            PvCaseStatus.Draft => "Draft",
            PvCaseStatus.DataEntryInProgress => "Data Entry In Progress",
            PvCaseStatus.ValidityPending => "Validity Pending",
            PvCaseStatus.InvalidFollowUpRequired => "Invalid Follow Up Required",
            PvCaseStatus.DuplicateCheckPending => "Duplicate Check Pending",
            PvCaseStatus.PvAssociateChecklistPending => "PV Associate Checklist Pending",
            PvCaseStatus.SubmittedToPvManager => "Submitted To PV Manager",
            PvCaseStatus.PvManagerReviewPending => "PV Manager Review Pending",
            PvCaseStatus.PvManagerChecklistPending => "PV Manager Checklist Pending",
            PvCaseStatus.ReturnedByPvManager => "Returned By PV Manager",
            PvCaseStatus.ResubmittedToPvManager => "Resubmitted To PV Manager",
            PvCaseStatus.ForwardedToMedicalReviewer => "Forwarded To Medical Reviewer",
            PvCaseStatus.MedicalReviewPending => "Medical Review Pending",
            PvCaseStatus.MedicalReviewerChecklistPending => "Medical Reviewer Checklist Pending",
            PvCaseStatus.ReturnedByMedicalReviewer => "Returned By Medical Reviewer",
            PvCaseStatus.AdditionalInformationRequired => "Additional Information Required",
            PvCaseStatus.MedicallyApproved => "Medically Approved",
            PvCaseStatus.CaseFinalized => "Case Finalized",
            PvCaseStatus.SubmissionPending => "Submission Pending",
            PvCaseStatus.Submitted => "Submitted",
            PvCaseStatus.AcknowledgementPending => "Acknowledgement Pending",
            PvCaseStatus.CaseClosed => "Case Closed",
            PvCaseStatus.Reopened => "Reopened",
            PvCaseStatus.MarkedAsDuplicate => "Marked As Duplicate",
            PvCaseStatus.MarkedAsInvalid => "Marked As Invalid",
            PvCaseStatus.OnHold => "On Hold",
            PvCaseStatus.ReturnedToPvAssociate => "Returned To PV Associate",
            PvCaseStatus.PvManagerReviewInProgress => "PV Manager Review In Progress",
            PvCaseStatus.SubmittedToMedicalReviewer => "Submitted To Medical Reviewer",
            PvCaseStatus.ReturnedToPvManager => "Returned To PV Manager",
            PvCaseStatus.MedicalReviewInProgress => "Medical Review In Progress",
            _ => status.ToString()
        };
    }

    private static PvCaseStatus FromStatusLabel(string label)
    {
        if (int.TryParse(label, out var numericValue) &&
            Enum.IsDefined(typeof(PvCaseStatus), numericValue))
        {
            return (PvCaseStatus)numericValue;
        }

        if (Enum.TryParse<PvCaseStatus>(label, ignoreCase: true, out var parsedStatus))
        {
            return parsedStatus;
        }

        var normalizedLabel = label.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase);

        foreach (var status in Enum.GetValues<PvCaseStatus>())
        {
            var normalizedStatusLabel = ToStatusLabel(status)
                .Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase);

            if (string.Equals(normalizedStatusLabel, normalizedLabel, StringComparison.OrdinalIgnoreCase))
            {
                return status;
            }
        }

        return PvCaseStatus.Draft;
    }
}
