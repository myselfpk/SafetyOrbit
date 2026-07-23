using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SafetyOrbit.Domain.Entities;
using SafetyOrbit.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace SafetyOrbit.Web.Services.E2B;

public sealed class E2BExchangeService : IE2BExchangeService
{
    private readonly ApplicationDbContext _context;
    private readonly IE2BExportService _exportService;

    public E2BExchangeService(ApplicationDbContext context, IE2BExportService exportService)
    {
        _context = context;
        _exportService = exportService;
    }

    public E2BMessageParseResult Parse(string xml)
    {
        var result = new E2BMessageParseResult();
        try
        {
            using var textReader = new StringReader(xml);
            using var reader = XmlReader.Create(textReader, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 5_000_000
            });
            var document = XDocument.Load(reader, LoadOptions.None);
            var root = document.Root ?? throw new XmlException("XML root is missing.");
            var rootName = root.Name.LocalName;
            result.MessageType = rootName.Contains("ACK", StringComparison.OrdinalIgnoreCase) ? "ACK" : "ICSR";

            result.MessageId = root.Descendants().FirstOrDefault(x => x.Name.LocalName == "id")?
                .Attributes().FirstOrDefault(x => x.Name.LocalName is "root" or "extension")?.Value ?? string.Empty;
            result.CaseNo = root.Descendants().Where(x => x.Name.LocalName == "investigationEvent")
                .Descendants().FirstOrDefault(x => x.Name.LocalName == "id")?.Attribute("extension")?.Value;

            if (result.MessageType == "ACK")
            {
                result.AcknowledgedMessageId = FindValue(root, "acknowledgedMessageId", "targetMessageId", "originalMessageId");
                result.AcknowledgementCode = FindValue(root, "acknowledgementCode", "ackCode", "code");
                result.AcknowledgementMessage = FindValue(root, "acknowledgementMessage", "text", "message");
            }

            if (string.IsNullOrWhiteSpace(result.MessageId)) result.Errors.Add("Message identifier is missing.");
            if (result.MessageType == "ICSR" && string.IsNullOrWhiteSpace(result.CaseNo)) result.Errors.Add("ICSR case identifier is missing.");
            if (result.MessageType == "ACK" && string.IsNullOrWhiteSpace(result.AcknowledgedMessageId)) result.Errors.Add("ACK target message identifier is missing.");
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException)
        {
            result.Errors.Add($"Invalid XML: {ex.Message}");
        }
        return result;
    }

    public async Task<E2BTransmission> QueueOutboundAsync(long caseId, long? submissionId, string? userId, CancellationToken cancellationToken = default)
    {
        var payload = await _exportService.ExportR3Async(caseId, cancellationToken);
        var xml = Encoding.UTF8.GetString(payload);
        var parsed = Parse(xml);
        if (!parsed.IsValid) throw new InvalidOperationException(string.Join(" ", parsed.Errors));

        var entity = new E2BTransmission
        {
            PvCaseId = caseId,
            CaseRegulatorySubmissionId = submissionId,
            MessageId = parsed.MessageId,
            Direction = "Outbound",
            MessageType = "ICSR",
            Status = "Queued",
            PayloadHash = Hash(xml),
            PayloadXml = xml,
            QueuedOnUtc = DateTime.UtcNow,
            CreatedBy = userId
        };
        _context.E2BTransmissions.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<E2BTransmission> RecordInboundAsync(string xml, string? userId, CancellationToken cancellationToken = default)
    {
        var parsed = Parse(xml);
        var payloadHash = Hash(xml);
        if (!string.IsNullOrWhiteSpace(parsed.MessageId))
        {
            var existing = await _context.E2BTransmissions.FirstOrDefaultAsync(
                x => x.MessageId == parsed.MessageId && !x.IsDeleted, cancellationToken);
            if (existing != null)
            {
                if (existing.PayloadHash == payloadHash)
                {
                    existing.IsDuplicateImport = true;
                    return existing;
                }
                throw new InvalidOperationException($"Message {parsed.MessageId} already exists with different content.");
            }
        }
        var entity = new E2BTransmission
        {
            MessageId = string.IsNullOrWhiteSpace(parsed.MessageId) ? $"INVALID-{Guid.NewGuid():N}" : parsed.MessageId,
            Direction = "Inbound",
            MessageType = parsed.MessageType,
            Status = parsed.IsValid ? "Received" : "ValidationFailed",
            PayloadHash = payloadHash,
            PayloadXml = xml,
            ValidationErrors = parsed.IsValid ? null : string.Join(Environment.NewLine, parsed.Errors),
            AcknowledgementCode = parsed.AcknowledgementCode,
            AcknowledgementMessage = parsed.AcknowledgementMessage,
            AcknowledgedOnUtc = parsed.MessageType == "ACK" && parsed.IsValid ? DateTime.UtcNow : null,
            CreatedBy = userId
        };

        if (parsed.MessageType == "ACK" && parsed.IsValid)
        {
            var outbound = await _context.E2BTransmissions.FirstOrDefaultAsync(
                x => x.Direction == "Outbound" && x.MessageId == parsed.AcknowledgedMessageId && !x.IsDeleted,
                cancellationToken);
            if (outbound != null)
            {
                entity.PvCaseId = outbound.PvCaseId;
                entity.CaseRegulatorySubmissionId = outbound.CaseRegulatorySubmissionId;
                outbound.Status = IsAccepted(parsed.AcknowledgementCode) ? "Acknowledged" : "Rejected";
                outbound.AcknowledgementCode = parsed.AcknowledgementCode;
                outbound.AcknowledgementMessage = parsed.AcknowledgementMessage;
                outbound.AcknowledgedOnUtc = DateTime.UtcNow;
                outbound.ModifiedBy = userId;
                outbound.ModifiedOnUtc = DateTime.UtcNow;
            }
        }

        _context.E2BTransmissions.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    private static string? FindValue(XElement root, params string[] names)
    {
        var element = root.Descendants().FirstOrDefault(x => names.Contains(x.Name.LocalName, StringComparer.OrdinalIgnoreCase));
        return element?.Attribute("value")?.Value ?? element?.Attribute("extension")?.Value ?? element?.Attribute("code")?.Value ?? element?.Value?.Trim();
    }

    private static bool IsAccepted(string? code) => code is not null &&
        (code.Equals("AA", StringComparison.OrdinalIgnoreCase) || code.Equals("ACCEPTED", StringComparison.OrdinalIgnoreCase) || code == "1");
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
