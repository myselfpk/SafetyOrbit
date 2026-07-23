using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SafetyOrbit.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Web.Services.E2B;

public sealed class E2BExportService : IE2BExportService
{
    private static readonly XNamespace Hl7 = "urn:hl7-org:v3";
    private readonly ApplicationDbContext _context;

    public E2BExportService(ApplicationDbContext context) => _context = context;

    public async Task<byte[]> ExportR3Async(long caseId, CancellationToken cancellationToken = default)
    {
        var pvCase = await _context.PvCases.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == caseId && !x.IsDeleted, cancellationToken)
            ?? throw new KeyNotFoundException("Case not found.");

        var patient = await _context.CasePatientDetails.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PvCaseId == caseId && !x.IsDeleted, cancellationToken);
        var reporter = await _context.CaseReporterDetails.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PvCaseId == caseId && !x.IsDeleted, cancellationToken);
        var events = await _context.CaseAdverseEventDetails.AsNoTracking()
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted).OrderBy(x => x.Id).ToListAsync(cancellationToken);
        var products = await _context.CaseSuspectProductDetails.AsNoTracking()
            .Where(x => x.PvCaseId == caseId && !x.IsDeleted).OrderBy(x => x.Id).ToListAsync(cancellationToken);

        var messageId = $"SAFETYORBIT-{pvCase.CaseNo}-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(Hl7 + "MCCI_IN200100UV01",
                new XAttribute("ITSVersion", "XML_1.0"),
                new XElement(Hl7 + "id", new XAttribute("root", messageId)),
                new XElement(Hl7 + "creationTime", new XAttribute("value", FormatDateTime(DateTime.UtcNow))),
                new XElement(Hl7 + "interactionId", new XAttribute("extension", "MCCI_IN200100UV01")),
                new XElement(Hl7 + "PORR_IN049016UV",
                    new XElement(Hl7 + "id", new XAttribute("extension", pvCase.CaseNo)),
                    new XElement(Hl7 + "creationTime", new XAttribute("value", FormatDateTime(DateTime.UtcNow))),
                    new XElement(Hl7 + "effectiveTime", new XAttribute("value", FormatDate(pvCase.ReceiptDate))),
                    new XElement(Hl7 + "subject",
                        new XElement(Hl7 + "investigationEvent",
                            new XElement(Hl7 + "id", new XAttribute("extension", pvCase.CaseNo)),
                            new XElement(Hl7 + "code", new XAttribute("code", "PAT_ADV_EVNT")),
                            new XElement(Hl7 + "text", pvCase.Narrative ?? pvCase.CaseNarrativeHtml ?? string.Empty),
                            BuildPatient(patient),
                            BuildReporter(reporter),
                            events.Select(BuildReaction),
                            products.Select(BuildDrug))))));

        await using var stream = new MemoryStream();
        await using (var writer = XmlWriter.Create(stream, new XmlWriterSettings
        {
            Async = true,
            Encoding = new UTF8Encoding(false),
            Indent = true
        }))
        {
            document.Save(writer);
            await writer.FlushAsync();
        }

        return stream.ToArray();
    }

    private static XElement BuildPatient(SafetyOrbit.Domain.Entities.CasePatientDetail? patient) =>
        new(Hl7 + "subjectOf2",
            new XElement(Hl7 + "patient",
                OptionalElement("name", patient?.PatientInitials),
                OptionalValue("birthTime", patient?.DateOfBirth is null ? null : FormatDate(patient.DateOfBirth.Value)),
                OptionalCode("administrativeGenderCode", patient?.Gender),
                OptionalValue("age", patient?.Age?.ToString(CultureInfo.InvariantCulture)),
                OptionalValue("weight", patient?.WeightKg?.ToString(CultureInfo.InvariantCulture))));

    private static XElement BuildReporter(SafetyOrbit.Domain.Entities.CaseReporterDetail? reporter) =>
        new(Hl7 + "author",
            new XElement(Hl7 + "assignedEntity",
                OptionalElement("name", reporter?.ReporterName),
                OptionalElement("telecom", reporter?.Email),
                OptionalElement("country", reporter?.Country),
                OptionalElement("qualification", reporter?.Qualification)));

    private static XElement BuildReaction(SafetyOrbit.Domain.Entities.CaseAdverseEventDetail reaction) =>
        new(Hl7 + "component",
            new XElement(Hl7 + "adverseEventAssessment",
                new XElement(Hl7 + "code",
                    new XAttribute("displayName", reaction.MedDraPreferredTerm ?? reaction.EventTerm),
                    reaction.MedDraCode is null ? null : new XAttribute("code", reaction.MedDraCode),
                    reaction.MedDraVersion is null ? null : new XAttribute("codeSystemVersion", reaction.MedDraVersion)),
                OptionalValue("effectiveTime", reaction.EventStartDate is null ? null : FormatDate(reaction.EventStartDate.Value)),
                OptionalElement("seriousness", reaction.IsSerious ? reaction.SeriousnessCriteria ?? "Serious" : "Non-serious"),
                OptionalElement("outcome", reaction.Outcome)));

    private static XElement BuildDrug(SafetyOrbit.Domain.Entities.CaseSuspectProductDetail product) =>
        new(Hl7 + "component",
            new XElement(Hl7 + "substanceAdministration",
                new XElement(Hl7 + "consumable",
                    new XElement(Hl7 + "manufacturedProduct",
                        new XElement(Hl7 + "name", product.ProductName),
                        OptionalElement("productCode", product.WhoDrugCode),
                        OptionalElement("dictionaryVersion", product.WhoDrugDictionaryVersion),
                        OptionalElement("ingredient", product.GenericName),
                        OptionalElement("lotNumberText", product.BatchNo))),
                OptionalElement("dose", Join(product.Dose, product.DoseUnit)),
                OptionalElement("route", product.Route),
                OptionalElement("indication", product.Indication),
                OptionalElement("causality", product.Causality)));

    private static XElement? OptionalElement(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new XElement(Hl7 + name, value.Trim());

    private static XElement? OptionalValue(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new XElement(Hl7 + name, new XAttribute("value", value));

    private static XElement? OptionalCode(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new XElement(Hl7 + name, new XAttribute("displayName", value.Trim()));

    private static string? Join(string? left, string? right) =>
        string.Join(' ', new[] { left, right }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private static string FormatDate(DateTime value) => value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
    private static string FormatDateTime(DateTime value) => value.ToUniversalTime().ToString("yyyyMMddHHmmss'Z'", CultureInfo.InvariantCulture);
}
