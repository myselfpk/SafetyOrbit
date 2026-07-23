using SafetyOrbit.Domain.Enums;
using SafetyOrbit.Web.Extensions;
using System.Net;

namespace SafetyOrbit.Web.Services.Email;

public static class PvEmailTemplateHelper
{
    public static string BuildCaseCreatedNotificationBody(
        string caseNo,
        string caseSource,
        DateTime receiptDate,
        string? reporterName,
        string? patientIdentifier,
        string? productName,
        string? eventTerm,
        bool isPatientIdentifiable,
        bool isReporterIdentifiable,
        bool isSuspectProductAvailable,
        bool isAdverseEventAvailable,
        bool isValidCase,
        bool isSerious,
        DateTime dueDate,
        PvCaseStatus status,
        string? assignedRole,
        string? narrative,
        string? remarks,
        string? createdByName)
    {
        var validityColor = isValidCase ? "#15803d" : "#b45309";
        var seriousnessColor = isSerious ? "#b91c1c" : "#15803d";

        return $@"
        <html>
        <body style='margin:0; padding:0; background:#edf2f7; font-family:Arial, Helvetica, sans-serif; color:#1f2937;'>
            <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='background:#edf2f7; padding:28px 0;'>
                <tr>
                    <td align='center' style='padding:0 14px;'>
                        <table role='presentation' width='760' cellpadding='0' cellspacing='0' style='width:760px; max-width:100%; border-collapse:separate; border-spacing:0;'>
                            <tr>
                                <td style='background:#0b3b63; border-radius:14px 14px 0 0; padding:0; overflow:hidden;'>
                                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;'>
                                        <tr>
                                            <td style='padding:26px 28px; background:#0b3b63; color:#ffffff;'>
                                                <div style='display:inline-block; padding:5px 10px; border:1px solid rgba(255,255,255,.35); border-radius:999px; font-size:12px; letter-spacing:.04em; text-transform:uppercase;'>SafetyOrbit Notification</div>
                                                <h1 style='margin:14px 0 8px; font-size:28px; line-height:1.2; font-weight:700;'>New PV Case Created</h1>
                                                <div style='font-size:15px; line-height:1.5; color:#dbeafe;'>A new pharmacovigilance case has been captured and is ready for review.</div>
                                            </td>
                                            <td width='210' style='padding:26px 28px 26px 0; background:#0b3b63; color:#ffffff; vertical-align:top;'>
                                                <div style='background:#ffffff; border-radius:12px; padding:14px; color:#0f172a; box-shadow:0 10px 24px rgba(15,23,42,.18);'>
                                                    <div style='font-size:11px; color:#64748b; text-transform:uppercase; letter-spacing:.05em;'>Case No</div>
                                                    <div style='font-size:18px; font-weight:700; color:#0b3b63; margin-top:4px;'>{Html(caseNo)}</div>
                                                    <div style='height:1px; background:#e5e7eb; margin:12px 0;'></div>
                                                    <div style='font-size:11px; color:#64748b; text-transform:uppercase; letter-spacing:.05em;'>Due Date</div>
                                                    <div style='font-size:14px; font-weight:700; margin-top:4px;'>{DateValue(dueDate)}</div>
                                                </div>
                                            </td>
                                        </tr>
                                    </table>
                                </td>
                            </tr>

                            <tr>
                                <td style='background:#ffffff; border-left:1px solid #dbe4f0; border-right:1px solid #dbe4f0; padding:24px 28px;'>
                                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='border-collapse:separate; border-spacing:10px; margin:-10px -10px 12px;'>
                                        <tr>
                                            {MetricCard("Status", status.ToDisplayName(), "#0b3b63", "#e0f2fe")}
                                            {MetricCard("Assigned Role", assignedRole, "#0b3b63", "#e0f2fe")}
                                        </tr>
                                        <tr>
                                            {MetricCard("Validity", isValidCase ? "Valid Case" : "Invalid / Follow-up Required", validityColor, isValidCase ? "#dcfce7" : "#fef3c7")}
                                            {MetricCard("Seriousness", isSerious ? "Serious" : "Non-serious", seriousnessColor, isSerious ? "#fee2e2" : "#dcfce7")}
                                        </tr>
                                    </table>

                                    {SectionTitle("Case Intake Details")}
                                    {DetailTable(new Dictionary<string, string?>
                    {
                        ["Case No"] = caseNo,
                        ["Case Source"] = caseSource,
                        ["Receipt Date"] = DateValue(receiptDate),
                        ["Due Date"] = DateValue(dueDate),
                        ["Reporter Name"] = reporterName,
                        ["Patient Identifier"] = patientIdentifier,
                        ["Product Name"] = productName,
                        ["Adverse Event / Reaction"] = eventTerm,
                        ["Created By"] = createdByName,
                        ["Created On"] = DateTime.Now.ToString("dd-MMM-yyyy HH:mm")
                    })}

                                    {SectionTitle("Minimum Criteria")}
                                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='border-collapse:separate; border-spacing:8px; margin:0 -8px 12px;'>
                                        <tr>
                                            {CriteriaPill("Patient Identifiable", isPatientIdentifiable)}
                                            {CriteriaPill("Reporter Identifiable", isReporterIdentifiable)}
                                        </tr>
                                        <tr>
                                            {CriteriaPill("Suspect Product Available", isSuspectProductAvailable)}
                                            {CriteriaPill("Adverse Event Available", isAdverseEventAvailable)}
                                        </tr>
                                    </table>

                                    {SectionTitle("Minimum Criteria Details")}
                                    {DetailTable(new Dictionary<string, string?>
                    {
                        ["Patient Identifiable"] = YesNo(isPatientIdentifiable),
                        ["Reporter Identifiable"] = YesNo(isReporterIdentifiable),
                        ["Suspect Product Available"] = YesNo(isSuspectProductAvailable),
                        ["Adverse Event Available"] = YesNo(isAdverseEventAvailable)
                    })}

                                    {SectionTitle("Narrative / Remarks")}
                                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='border-collapse:separate; border-spacing:0; border:1px solid #dbe4f0; border-radius:12px; overflow:hidden;'>
                                        <tr>
                                            <td style='padding:14px 16px; background:#f8fafc; border-bottom:1px solid #dbe4f0;'>
                                                <div style='font-size:12px; color:#64748b; text-transform:uppercase; letter-spacing:.04em; margin-bottom:6px;'>Narrative</div>
                                                <div style='font-size:14px; line-height:1.6; white-space:pre-line; color:#1f2937;'>{Html(narrative)}</div>
                                            </td>
                                        </tr>
                                        <tr>
                                            <td style='padding:14px 16px; background:#ffffff;'>
                                                <div style='font-size:12px; color:#64748b; text-transform:uppercase; letter-spacing:.04em; margin-bottom:6px;'>Remarks</div>
                                                <div style='font-size:14px; line-height:1.6; white-space:pre-line; color:#1f2937;'>{Html(remarks)}</div>
                                            </td>
                                        </tr>
                                    </table>

                                    <div style='margin-top:22px; padding:14px 16px; background:#eff6ff; border:1px solid #bfdbfe; border-radius:12px; color:#1e3a8a; font-size:14px; line-height:1.55;'>
                                        Please login to SafetyOrbit system for review and further action.
                                    </div>
                                </td>
                            </tr>

                            <tr>
                                <td style='background:#f8fafc; border:1px solid #dbe4f0; border-top:0; padding:16px 28px; border-radius:0 0 14px 14px; color:#64748b; font-size:12px; line-height:1.5;'>
                                    This is an automated notification from SafetyOrbit. Please do not reply to this email.
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
            </table>
        </body>
        </html>";
    }

    public static string BuildCaseNotificationBody(
        string title,
        string caseNo,
        string? productName,
        string? eventTerm,
        PvCaseStatus status,
        string? assignedRole,
        string? message,
        string? remarks)
    {
        var safeTitle = Html(title);
        var safeCaseNo = Html(caseNo);
        var safeProduct = Html(productName);
        var safeEvent = Html(eventTerm);
        var safeStatus = Html(status.ToDisplayName());
        var safeRole = Html(assignedRole);
        var safeMessage = Html(message);
        var safeRemarks = Html(remarks);

        return $@"
        <html>
        <body style='font-family:Arial, sans-serif; font-size:14px; color:#333;'>
            <h3 style='color:#0d6efd;'>{safeTitle}</h3>

            <p>{safeMessage}</p>

            <table style='border-collapse:collapse; width:100%; max-width:700px;'>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px; width:220px;'><strong>Case No</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeCaseNo}</td>
                </tr>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px;'><strong>Product</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeProduct}</td>
                </tr>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px;'><strong>Adverse Event</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeEvent}</td>
                </tr>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px;'><strong>Status</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeStatus}</td>
                </tr>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px;'><strong>Assigned Role</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeRole}</td>
                </tr>
                <tr>
                    <td style='border:1px solid #ddd; padding:8px;'><strong>Remarks</strong></td>
                    <td style='border:1px solid #ddd; padding:8px;'>{safeRemarks}</td>
                </tr>
            </table>

            <p style='margin-top:16px;'>
                Please login to SafetyOrbit system for further action.
            </p>

            <p style='color:#777; font-size:12px;'>
                This is an automated notification from SafetyOrbit. Please do not reply to this email.
            </p>
        </body>
        </html>";
    }

    private static string Html(string? value)
    {
        return WebUtility.HtmlEncode(value ?? "-");
    }

    private static string DateValue(DateTime value)
    {
        return value.ToString("dd-MMM-yyyy");
    }

    private static string YesNo(bool value)
    {
        return value ? "Yes" : "No";
    }

    private static string DetailTable(Dictionary<string, string?> data)
    {
        var rows = new System.Text.StringBuilder();

        foreach (var item in data)
        {
            rows.Append($@"
                <tr>
                    <td style='width:230px; padding:11px 13px; border:1px solid #dbe4f0; background:#f8fafc; color:#475569; font-weight:bold; vertical-align:top;'>{Html(item.Key)}</td>
                    <td style='padding:11px 13px; border:1px solid #dbe4f0; color:#111827; vertical-align:top;'>{Html(item.Value)}</td>
                </tr>");
        }

        return $@"
            <table role='presentation' style='width:100%; border-collapse:collapse; font-size:14px; margin-bottom:12px;'>
                {rows}
            </table>";
    }

    private static string SectionTitle(string title)
    {
        return $@"
            <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='margin:22px 0 10px;'>
                <tr>
                    <td style='width:5px; background:#0b3b63; border-radius:6px;'></td>
                    <td style='padding-left:10px; font-size:17px; font-weight:700; color:#0b3b63;'>{Html(title)}</td>
                </tr>
            </table>";
    }

    private static string MetricCard(string label, string? value, string color, string background)
    {
        return $@"
            <td style='width:50%; padding:0;'>
                <div style='background:{background}; border:1px solid #dbe4f0; border-radius:12px; padding:13px 14px; min-height:58px;'>
                    <div style='font-size:12px; color:#64748b; text-transform:uppercase; letter-spacing:.04em;'>{Html(label)}</div>
                    <div style='font-size:15px; font-weight:700; color:{color}; margin-top:5px; line-height:1.35;'>{Html(value)}</div>
                </div>
            </td>";
    }

    private static string CriteriaPill(string label, bool value)
    {
        var color = value ? "#166534" : "#991b1b";
        var background = value ? "#dcfce7" : "#fee2e2";
        var border = value ? "#bbf7d0" : "#fecaca";

        return $@"
            <td style='width:50%; padding:0;'>
                <div style='background:{background}; border:1px solid {border}; border-radius:999px; padding:9px 12px; color:{color}; font-size:13px; font-weight:700;'>
                    {Html(label)}: {YesNo(value)}
                </div>
            </td>";
    }

    public static string BuildSlaAlertSummaryBody(
    string title,
    string message,
    IEnumerable<(string CaseNo, string? ProductName, string? EventTerm, string Seriousness, string DueDate, string DaysInfo, string EscalationLevel, string Status, string? AssignedRole)> cases)
    {
        var rows = new System.Text.StringBuilder();

        foreach (var item in cases)
        {
            rows.Append($@"
            <tr>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.CaseNo)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.ProductName)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.EventTerm)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.Seriousness)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.DueDate)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.DaysInfo)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.EscalationLevel)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.Status)}</td>
                <td style='border:1px solid #ddd; padding:8px;'>{Html(item.AssignedRole)}</td>
            </tr>");
        }

        return $@"
    <html>
    <body style='font-family:Arial, sans-serif; font-size:14px; color:#333;'>
        <h3 style='color:#0d6efd;'>{Html(title)}</h3>

        <p>{Html(message)}</p>

        <table style='border-collapse:collapse; width:100%;'>
            <thead>
                <tr>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Case No</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Product</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Event</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Seriousness</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Due Date</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>SLA/TAT</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Escalation</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Status</th>
                    <th style='border:1px solid #ddd; padding:8px; text-align:left;'>Assigned Role</th>
                </tr>
            </thead>
            <tbody>
                {rows}
            </tbody>
        </table>

        <p style='margin-top:16px;'>
            Please login to SafetyOrbit system for further action.
        </p>

        <p style='color:#777; font-size:12px;'>
            This is an automated SLA/TAT alert from SafetyOrbit. Please do not reply to this email.
        </p>
    </body>
    </html>";
    }
}
