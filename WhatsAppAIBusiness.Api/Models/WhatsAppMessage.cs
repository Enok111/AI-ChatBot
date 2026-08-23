namespace WhatsAppAIBusiness.Api.Models;

public class WhatsAppMessage
{
    public int WhatsAppMessageId { get; set; }
    public int TenantId { get; set; }
    public int WhatsAppConversationId { get; set; }
    public string Direction { get; set; } = string.Empty;
    public string SenderType { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public string? MetaMessageId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public WhatsAppConversation? Conversation { get; set; }
}