namespace IronPulse.Api.Services;

public record SendWhatsAppInput(
    int? MemberId,
    string RecipientName,
    string RecipientPhone,
    string MessageType,
    string MessageBody,
    string? DedupeKey = null,
    int? AnnouncementId = null
);

public record SendWhatsAppResult(
    bool Sent,
    bool SkippedDuplicate,
    int? LogId,
    string Status,
    string Provider,
    string? ExternalMessageId = null,
    string? Error = null
);

public interface IWhatsAppService
{
    Task<SendWhatsAppResult> SendMessageAsync(SendWhatsAppInput input);
}
