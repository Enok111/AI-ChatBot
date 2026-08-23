namespace WhatsAppAIBusiness.Api.DTOs.WhatsApp;

public class WhatsAppMessageLogDto
{
    public int MessageId { get; set; }
    public int TenantId { get; set; }
    public string CustomerPhone { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public string SenderType { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public string? MetaMessageId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
