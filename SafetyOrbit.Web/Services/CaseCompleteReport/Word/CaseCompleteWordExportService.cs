using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SafetyOrbit.Web.Extensions;
using SafetyOrbit.Web.Models.CaseCompleteReport;
using System.Net;
using System.Text.RegularExpressions;

namespace SafetyOrbit.Web.Services.CaseCompleteReport.Word;

public class CaseCompleteWordExportService
{
    public byte[] Generate(CaseCompleteReportViewModel model)
    {
        using var stream = new MemoryStream();

        using (var wordDocument = WordprocessingDocument.Create(
                   stream,
                   WordprocessingDocumentType.Document,
                   true))
        {
            var mainPart = wordDocument.AddMainDocumentPart();
            mainPart.Document = new Document();

            var body = new Body();

            body.Append(Title("SafetyOrbit — Complete PV Case Report"));
            body.Append(Para($"Case No: {model.CaseNo}"));
            body.Append(Para($"Status: {model.Status.ToDisplayName()}"));
            body.Append(Para($"Generated On: {DateTime.Now:dd-MMM-yyyy HH:mm}"));

            body.Append(SectionHeading("Case Summary"));
            body.Append(KeyValueTable(new Dictionary<string, string?>
            {
                ["Case No"] = model.CaseNo,
                ["Case Source"] = model.CaseSource,
                ["Receipt Date"] = Dt(model.ReceiptDate),
                ["Due Date"] = Dt(model.DueDate),
                ["Validity"] = model.IsValidCase ? "Valid" : "Invalid",
                ["Seriousness"] = model.IsSerious ? "Serious" : "Non-serious",
                ["Product"] = model.InitialProductName,
                ["Event"] = model.InitialEventTerm,
                ["Initial Narrative"] = model.InitialNarrative,
            }));

            body.Append(SectionHeading("1. Patient Details"));
            body.Append(KeyValueTable(new Dictionary<string, string?>
            {
                ["Patient Identifier"] = model.Patient.PatientIdentifier,
                ["Patient Initials"] = model.Patient.PatientInitials,
                ["Date of Birth"] = Dt(model.Patient.DateOfBirth),
                ["Age"] = Join(model.Patient.Age?.ToString(), model.Patient.AgeUnit),
                ["Gender"] = model.Patient.Gender,
                ["Weight"] = model.Patient.WeightKg.HasValue ? $"{model.Patient.WeightKg} kg" : "-",
                ["Height"] = model.Patient.HeightCm.HasValue ? $"{model.Patient.HeightCm} cm" : "-",
                ["Pregnant"] = model.Patient.IsPregnant ? "Yes" : "No",
                ["Pregnancy Remarks"] = model.Patient.PregnancyRemarks,
                ["Relevant Medical History"] = model.Patient.RelevantMedicalHistory,
                ["Allergy History"] = model.Patient.AllergyHistory,
                ["Other Patient Information"] = model.Patient.OtherPatientInformation
            }));

            body.Append(SectionHeading("2. Reporter Details"));
            body.Append(KeyValueTable(new Dictionary<string, string?>
            {
                ["Reporter Name"] = model.Reporter.ReporterName,
                ["Reporter Type"] = model.Reporter.ReporterType,
                ["Qualification"] = model.Reporter.Qualification,
                ["Organization"] = model.Reporter.OrganizationName,
                ["Department"] = model.Reporter.Department,
                ["Email"] = model.Reporter.Email,
                ["Phone"] = model.Reporter.Phone,
                ["Address"] = model.Reporter.Address,
                ["City"] = model.Reporter.City,
                ["State"] = model.Reporter.State,
                ["Country"] = model.Reporter.Country,
                ["Date of Report"] = Dt(model.Reporter.DateOfReport),
                ["Consent for Follow-up"] = model.Reporter.ConsentForFollowUp ? "Yes" : "No",
                ["Remarks"] = model.Reporter.ReporterRemarks
            }));

            body.Append(SectionHeading("3. Adverse Event Details"));
            body.Append(AdverseEventTable(model.AdverseEvents));

            body.Append(SectionHeading("4. Suspect Product Details"));
            body.Append(SuspectProductTable(model.SuspectProducts));

            body.Append(SectionHeading("5. Concomitant Medications"));
            body.Append(ConcomitantTable(model.ConcomitantMedications));

            body.Append(SectionHeading("6. Lab Details"));
            body.Append(LabTable(model.LabDetails));

            body.Append(SectionHeading("7. Narrative"));
            body.Append(Para(HtmlToText(model.Narrative)));

            mainPart.Document.Append(body);
            mainPart.Document.Save();
        }

        return stream.ToArray();
    }

    private static Paragraph Title(string text)
    {
        return new Paragraph(
            new ParagraphProperties(
                new Justification { Val = JustificationValues.Center },
                new SpacingBetweenLines { After = "200" }),
            new Run(
                new RunProperties(
                    new Bold(),
                    new FontSize { Val = "32" },
                    new Color { Val = "1F4E79" }),
                new Text(text)));
    }

    private static Paragraph SectionHeading(string text)
    {
        return new Paragraph(
            new ParagraphProperties(
                new SpacingBetweenLines { Before = "240", After = "120" }),
            new Run(
                new RunProperties(
                    new Bold(),
                    new FontSize { Val = "24" },
                    new Color { Val = "1F4E79" }),
                new Text(text)));
    }

    private static Paragraph Para(string? text)
    {
        return new Paragraph(
            new Run(
                new RunProperties(new FontSize { Val = "20" }),
                new Text(string.IsNullOrWhiteSpace(text) ? "-" : text)
                {
                    Space = SpaceProcessingModeValues.Preserve
                }));
    }

    private static Table KeyValueTable(Dictionary<string, string?> data)
    {
        var table = BaseTable();

        foreach (var item in data)
        {
            var row = new TableRow();

            row.Append(Cell(item.Key, true));
            row.Append(Cell(V(item.Value), false));

            table.Append(row);
        }

        return table;
    }

    private static Table ConcomitantTable(List<ConcomitantMedicationReportSection> items)
    {
        var table = BaseTable();

        if (!items.Any())
        {
            table.Append(Row("No concomitant medication records available.", ""));
            return table;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            table.Append(Row($"Concomitant Medication {index + 1}", ""));
            table.Append(Row("Medication Name", item.MedicationName));
            table.Append(Row("Dose", item.Dose));
            table.Append(Row("Dose Unit", item.DoseUnit));
            table.Append(Row("Route", item.Route));
            table.Append(Row("Frequency", item.Frequency));
            table.Append(Row("Start Date", Dt(item.TherapyStartDate)));
            table.Append(Row("Stop Date", Dt(item.TherapyStopDate)));
            table.Append(Row("Indication", item.Indication));
            table.Append(Row("Medication given for adverse event treatment", item.IsMedicationForEventTreatment ? "Yes" : "No"));
            table.Append(Row("Remarks", item.Remarks));
        }

        return table;
    }

    private static Table AdverseEventTable(List<AdverseEventReportSection> items)
    {
        var table = BaseTable();

        if (!items.Any())
        {
            table.Append(Row("No adverse event records available.", ""));
            return table;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            table.Append(Row($"Adverse Event {index + 1}", ""));
            table.Append(Row("Event Term", item.EventTerm));
            table.Append(Row("Event Start Date", Dt(item.EventStartDate)));
            table.Append(Row("Event Stop Date", Dt(item.EventEndDate)));
            table.Append(Row("Event Description", item.EventDescription));
            table.Append(Row("Serious", item.IsSerious ? "Yes" : "No"));
            table.Append(Row("Seriousness Criteria", item.SeriousnessCriteria));
            table.Append(Row("Severity", item.Severity));
            table.Append(Row("Outcome", item.Outcome));
            table.Append(Row("Death Date", Dt(item.DeathDate)));
            table.Append(Row("Cause of Death", item.CauseOfDeath));
            table.Append(Row("Hospitalized", item.WasHospitalized ? "Yes" : "No"));
            table.Append(Row("Hospitalization Date", Dt(item.HospitalizationDate)));
            table.Append(Row("Discharge Date", Dt(item.DischargeDate)));
            table.Append(Row("Treatment Given for Event", item.TreatmentGiven));
            table.Append(Row("Event Remarks", item.EventRemarks));
        }

        return table;
    }

    private static Table SuspectProductTable(List<SuspectProductReportSection> items)
    {
        var table = BaseTable();

        if (!items.Any())
        {
            table.Append(Row("No suspect product records available.", ""));
            return table;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];

            table.Append(Row($"Suspect Product {index + 1}", ""));
            table.Append(Row("Product Name", item.ProductName));
            table.Append(Row("Generic Name", item.GenericName));
            table.Append(Row("Batch No", item.BatchNo));
            table.Append(Row("Expiry Date", Dt(item.ExpiryDate)));
            table.Append(Row("Dose", Join(item.Dose, item.DoseUnit)));
            table.Append(Row("Route", item.Route));
            table.Append(Row("Frequency", item.Frequency));
            table.Append(Row("Start Date", Dt(item.TherapyStartDate)));
            table.Append(Row("Stop Date", Dt(item.TherapyStopDate)));
            table.Append(Row("Indication", item.Indication));
            table.Append(Row("Action Taken", item.ActionTaken));
            table.Append(Row("Dechallenge", item.Dechallenge));
            table.Append(Row("Rechallenge", item.Rechallenge));
            table.Append(Row("Causality Assessment", item.CausalityAssessment));
            table.Append(Row("Remarks", item.ProductRemarks));
        }

        return table;
    }

    private static Table LabTable(List<LabDetailReportSection> items)
    {
        var table = BaseTable();

        table.Append(HeaderRow("Test", "Date", "Result", "Unit", "Normal Range", "Clinical Significance / Remarks"));

        if (!items.Any())
        {
            table.Append(Row("No lab detail records available.", "", "", "", "", ""));
            return table;
        }

        foreach (var item in items)
        {
            table.Append(Row(
                item.TestName,
                Dt(item.TestDate),
                item.ResultValue,
                item.Unit,
                item.NormalRange,
                Join(item.ClinicalSignificance, item.Remarks)));
        }

        return table;
    }

    private static Table BaseTable()
    {
        return new Table(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableLayout { Type = TableLayoutValues.Autofit },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4 },
                    new BottomBorder { Val = BorderValues.Single, Size = 4 },
                    new LeftBorder { Val = BorderValues.Single, Size = 4 },
                    new RightBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));
    }

    private static TableRow HeaderRow(params string[] headers)
    {
        var row = new TableRow();

        foreach (var header in headers)
        {
            row.Append(Cell(header, true));
        }

        return row;
    }

    private static TableRow Row(params string?[] values)
    {
        var row = new TableRow();

        foreach (var value in values)
        {
            row.Append(Cell(V(value), false));
        }

        return row;
    }

    private static TableCell Cell(string text, bool header)
    {
        var props = new TableCellProperties(
            new TableCellWidth { Type = TableWidthUnitValues.Auto });

        var runProps = new RunProperties(
            new FontSize { Val = "18" });

        if (header)
        {
            runProps.Append(new Bold());
            runProps.Append(new Color { Val = "1F4E79" });
        }

        return new TableCell(
            props,
            new Paragraph(
                new Run(
                    runProps,
                    new Text(text)
                    {
                        Space = SpaceProcessingModeValues.Preserve
                    })));
    }

    private static string V(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value;
    }

    private static string Dt(DateTime? date)
    {
        return date.HasValue ? date.Value.ToString("dd-MMM-yyyy") : "-";
    }

    private static string Dt(DateTime date)
    {
        return date.ToString("dd-MMM-yyyy");
    }

    private static string Join(params string?[] values)
    {
        var result = values
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim())
            .ToList();

        return result.Any() ? string.Join(" ", result) : "-";
    }

    private static string HtmlToText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return "Narrative not available.";
        }

        var text = html;

        text = Regex.Replace(text, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "</p>", "\n\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<li>", "• ", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "</li>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<.*?>", string.Empty);

        return WebUtility.HtmlDecode(text).Trim();
    }
}
