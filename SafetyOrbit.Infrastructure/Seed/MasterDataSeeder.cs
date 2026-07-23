using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Domain.Identity;
using SafetyOrbit.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Infrastructure.Seed;

public static class MasterDataSeeder
{
    private const string SeedUser = "System Reference Seed";
    private const string ReferenceRemark = "Reference/demo master data; verify organisation-specific details before production use.";

    public static async Task SeedAsync(ApplicationDbContext dbContext)
    {
        await SeedCommonOptionsAsync(dbContext);
        await SeedChecklistsAsync(dbContext);
        await SeedReferenceProductsAsync(dbContext);
        await SeedReferenceSponsorAndStudyAsync(dbContext);
        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedCommonOptionsAsync(ApplicationDbContext dbContext)
    {
        var options = new Dictionary<CommonMasterType, string[]>
        {
            [CommonMasterType.ReporterType] =
            ["Physician", "Pharmacist", "Nurse", "Other Healthcare Professional", "Consumer/Patient", "Lawyer", "Regulatory Authority", "Literature Author", "Study Investigator", "Dentist", "Midwife", "Psychologist", "Paramedic/Emergency Medical Technician", "Laboratory Professional", "Coroner/Medical Examiner", "Parent/Caregiver", "Researcher", "Company/MAH Representative", "Distributor/Importer", "Poison Control Centre", "Other Non-Healthcare Professional", "Unknown"],
            [CommonMasterType.SeriousnessCriteria] =
            ["Death", "Life-threatening", "Hospitalization - Initial", "Hospitalization - Prolonged", "Disability or Permanent Damage", "Congenital Anomaly or Birth Defect", "Other Medically Important Condition"],
            [CommonMasterType.Outcome] =
            ["Recovered/Resolved", "Recovering/Resolving", "Not Recovered/Not Resolved", "Recovered/Resolved with Sequelae", "Fatal", "Unknown"],
            [CommonMasterType.Route] =
            ["Oral", "Intravenous", "Intramuscular", "Subcutaneous", "Intradermal", "Topical", "Transdermal", "Inhalation", "Intranasal", "Ophthalmic", "Otic", "Rectal", "Vaginal", "Sublingual", "Buccal", "Intrathecal", "Epidural", "Intra-articular", "Intraperitoneal", "Intrauterine", "Implant", "Transmammary", "Unknown", "Other"],
            [CommonMasterType.Frequency] =
            ["Once", "Once Daily", "Twice Daily", "Three Times Daily", "Four Times Daily", "Every Other Day", "Weekly", "Twice Weekly", "Monthly", "Every Hour", "Every 4 Hours", "Every 6 Hours", "Every 8 Hours", "Every 12 Hours", "As Needed", "Continuous", "Unknown", "Other"],
            [CommonMasterType.Causality] =
            ["Certain", "Probable/Likely", "Possible", "Unlikely", "Conditional/Unclassified", "Unassessable/Unclassifiable"],
            [CommonMasterType.CaseSource] =
            ["Spontaneous Report", "Clinical Trial / Interventional Study", "Non-interventional Study", "Post-Authorization Safety Study", "Bioavailability/Bioequivalence Study", "Registry", "Pregnancy Registry", "Patient Support Program", "Disease Management Program", "Market Research Program", "Organized Data Collection System", "Compassionate Use Program", "Named Patient / Individual Patient Use", "Scientific/Medical Literature", "Regulatory Authority", "Business/License Partner", "Contract Research Organization", "Distributor/Importer", "Healthcare Institution", "Medical Information Enquiry", "Sales Representative/Field Force", "Company Website/Web Form", "Mobile Application", "Email", "Telephone/Call Center", "Social Media", "Other Digital Media", "Poison Control Center", "Legal/Litigation", "Product Quality Complaint", "Medication Error Report", "Occupational Exposure Program", "Vaccination Program", "Other", "Unknown"],
            [CommonMasterType.SubmissionAuthority] =
            ["CDSCO - India", "US FDA", "EMA/EudraVigilance - European Union", "MHRA - United Kingdom", "Health Canada", "TGA - Australia", "PMDA - Japan", "Swissmedic - Switzerland", "Medsafe - New Zealand", "SAHPRA - South Africa", "ANVISA - Brazil", "NMPA - China", "MFDS - South Korea", "HSA - Singapore", "WHO Programme for International Drug Monitoring"],
            [CommonMasterType.ProductType] =
            ["Prescription Medicine", "Over-the-Counter Medicine", "Biological Product", "Vaccine", "Medical Device", "Combination Product", "Herbal/Traditional Medicine", "Homeopathic Product", "Dietary Supplement", "Cosmetic", "Investigational Medicinal Product", "Other"]
        };

        foreach (var (masterType, names) in options)
        {
            var existingNames = await dbContext.CommonMasterOptions
                .Where(x => x.MasterType == masterType && !x.IsDeleted)
                .Select(x => x.Name)
                .ToListAsync();
            var existing = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < names.Length; index++)
            {
                if (existing.Contains(names[index])) continue;

                dbContext.CommonMasterOptions.Add(new CommonMasterOption
                {
                    MasterType = masterType,
                    Name = names[index],
                    Code = $"{GetCodePrefix(masterType)}{index + 1:00}",
                    Description = "Reference option aligned with standard pharmacovigilance case processing terminology.",
                    DisplayOrder = index + 1,
                    CreatedBy = SeedUser
                });
            }
        }
    }

    private static async Task SeedChecklistsAsync(ApplicationDbContext dbContext)
    {
        var definitions = new[]
        {
            new ChecklistDefinition("PV Associate ICSR Data Entry Checklist", AppRoles.PvAssociate, "PV Associate Data Entry",
            [
                "Confirm an identifiable patient is documented.",
                "Confirm an identifiable reporter and contact details are documented.",
                "Confirm at least one suspect product is documented.",
                "Confirm at least one adverse event/reaction is documented.",
                "Verify initial receipt date and latest information date.",
                "Verify case source and report type classification.",
                "Capture patient demographics and relevant medical history.",
                "Capture reporter qualification and country.",
                "Capture suspect product name, indication, dose, route, dates and batch number when applicable.",
                "Capture event term, onset date, seriousness criteria, outcome and treatment.",
                "Capture concomitant medicines and relevant laboratory data.",
                "Document dechallenge and rechallenge information when available.",
                "Perform and document duplicate search.",
                "Prepare a clear chronological case narrative.",
                "Attach and classify all relevant source documents.",
                "Document follow-up requirements for missing clinically significant information."
            ]),
            new ChecklistDefinition("PV Manager ICSR Quality Review Checklist", AppRoles.PvManager, "PV Manager QC Review",
            [
                "Verify the four minimum criteria for a valid ICSR.",
                "Verify case number, receipt dates, source and report type.",
                "Confirm duplicate assessment is complete and justified.",
                "Verify patient and reporter information against source documents.",
                "Verify suspect, interacting and concomitant product classification.",
                "Verify event coding, seriousness criteria and outcome consistency.",
                "Verify dose, route, therapy dates, indication, batch and action taken.",
                "Verify chronology and medical coherence of the narrative.",
                "Check dechallenge, rechallenge and causality information for consistency.",
                "Confirm relevant medical history, laboratory data and attachments are included.",
                "Confirm privacy/confidential information is handled appropriately.",
                "Assess expectedness/listedness against the applicable reference safety information.",
                "Determine reporting category and regulatory due date.",
                "Confirm follow-up attempts and outstanding queries are documented.",
                "Record QC findings and approve or return the case with actionable comments."
            ]),
            new ChecklistDefinition("Medical Reviewer Clinical Assessment Checklist", AppRoles.MedicalReviewer, "Medical Reviewer Assessment",
            [
                "Review the complete source documentation and chronological narrative.",
                "Confirm diagnosis/event terms appropriately represent the clinical information.",
                "Assess seriousness criteria and medically important event classification.",
                "Assess event outcome and current patient status.",
                "Evaluate temporal relationship between product exposure and event onset.",
                "Evaluate dechallenge and rechallenge evidence.",
                "Evaluate alternative etiologies, underlying disease and confounding factors.",
                "Review concomitant medicines, interactions and relevant laboratory findings.",
                "Assign and justify causality for each suspect product-event pair.",
                "Assess expectedness/listedness using current reference safety information.",
                "Identify additional medically relevant follow-up questions.",
                "Confirm narrative medical accuracy, completeness and consistency.",
                "Document medical assessment and benefit-risk significance.",
                "Approve the case or return it with clear medical-review comments."
            ])
        };

        foreach (var definition in definitions)
        {
            var checklist = await dbContext.ChecklistMasters
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.ChecklistName == definition.Name && !x.IsDeleted);

            if (checklist is null)
            {
                checklist = new ChecklistMaster
                {
                    ChecklistName = definition.Name,
                    ApplicableRole = definition.Role,
                    ApplicableStage = definition.Stage,
                    VersionNo = "1.0",
                    EffectiveFrom = DateTime.UtcNow.Date,
                    CreatedBy = SeedUser
                };
                dbContext.ChecklistMasters.Add(checklist);
            }

            var existingItems = checklist.Items.Select(x => x.ItemText)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < definition.Items.Length; index++)
            {
                if (existingItems.Contains(definition.Items[index])) continue;
                checklist.Items.Add(new ChecklistItem
                {
                    ItemText = definition.Items[index],
                    IsMandatory = true,
                    DisplayOrder = index + 1,
                    CreatedBy = SeedUser
                });
            }
        }
    }

    private static async Task SeedReferenceProductsAsync(ApplicationDbContext dbContext)
    {
        var products = new[]
        {
            new ProductMaster { ProductName = "Paracetamol 500 mg Tablet", GenericName = "Paracetamol", ProductCode = "REF-PAR-500", ProductType = "Over-the-Counter Medicine", Strength = "500 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Ibuprofen 400 mg Tablet", GenericName = "Ibuprofen", ProductCode = "REF-IBU-400", ProductType = "Over-the-Counter Medicine", Strength = "400 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Amoxicillin 500 mg Capsule", GenericName = "Amoxicillin", ProductCode = "REF-AMX-500", ProductType = "Prescription Medicine", Strength = "500 mg", DosageForm = "Capsule" },
            new ProductMaster { ProductName = "Metformin 500 mg Tablet", GenericName = "Metformin", ProductCode = "REF-MET-500", ProductType = "Prescription Medicine", Strength = "500 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Amlodipine 5 mg Tablet", GenericName = "Amlodipine", ProductCode = "REF-AML-005", ProductType = "Prescription Medicine", Strength = "5 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Atorvastatin 10 mg Tablet", GenericName = "Atorvastatin", ProductCode = "REF-ATV-010", ProductType = "Prescription Medicine", Strength = "10 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Omeprazole 20 mg Capsule", GenericName = "Omeprazole", ProductCode = "REF-OMP-020", ProductType = "Prescription Medicine", Strength = "20 mg", DosageForm = "Capsule" },
            new ProductMaster { ProductName = "Cetirizine 10 mg Tablet", GenericName = "Cetirizine", ProductCode = "REF-CTZ-010", ProductType = "Over-the-Counter Medicine", Strength = "10 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Azithromycin 500 mg Tablet", GenericName = "Azithromycin", ProductCode = "REF-AZM-500", ProductType = "Prescription Medicine", Strength = "500 mg", DosageForm = "Tablet" },
            new ProductMaster { ProductName = "Diclofenac 50 mg Tablet", GenericName = "Diclofenac", ProductCode = "REF-DCF-050", ProductType = "Prescription Medicine", Strength = "50 mg", DosageForm = "Tablet" }
        };

        var existingCodes = (await dbContext.ProductMasters.Select(x => x.ProductCode).ToListAsync())
            .Where(x => x is not null).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var product in products.Where(x => !existingCodes.Contains(x.ProductCode)))
        {
            product.ManufacturerName = "To be configured";
            product.MarketingAuthorizationHolder = "To be configured";
            product.Remarks = ReferenceRemark;
            product.CreatedBy = SeedUser;
            dbContext.ProductMasters.Add(product);
        }
    }

    private static async Task SeedReferenceSponsorAndStudyAsync(ApplicationDbContext dbContext)
    {
        const string sponsorCode = "REF-SPONSOR";
        var sponsor = await dbContext.SponsorMasters.FirstOrDefaultAsync(x => x.SponsorCode == sponsorCode);
        if (sponsor is null)
        {
            sponsor = new SponsorMaster { SponsorName = "Reference Safety Programme Sponsor", SponsorCode = sponsorCode, Remarks = ReferenceRemark, CreatedBy = SeedUser };
            dbContext.SponsorMasters.Add(sponsor);
        }

        if (!await dbContext.StudyMasters.AnyAsync(x => x.StudyCode == "REF-PMS-001"))
        {
            dbContext.StudyMasters.Add(new StudyMaster
            {
                StudyTitle = "Reference Post-Marketing Safety Surveillance Programme",
                ProtocolNo = "REF-PV-PMS-001",
                StudyCode = "REF-PMS-001",
                SponsorMaster = sponsor,
                StudyType = "Post-Marketing Observational",
                Indication = "To be configured",
                Remarks = ReferenceRemark,
                CreatedBy = SeedUser
            });
        }
    }

    private static string GetCodePrefix(CommonMasterType masterType) => masterType switch
    {
        CommonMasterType.ReporterType => "RT",
        CommonMasterType.SeriousnessCriteria => "SC",
        CommonMasterType.Outcome => "OC",
        CommonMasterType.Route => "ROA",
        CommonMasterType.Frequency => "FQ",
        CommonMasterType.Causality => "CAU",
        CommonMasterType.CaseSource => "CS",
        CommonMasterType.SubmissionAuthority => "AUTH",
        CommonMasterType.ProductType => "PT",
        _ => "MD"
    };

    private sealed record ChecklistDefinition(string Name, string Role, string Stage, string[] Items);
}
