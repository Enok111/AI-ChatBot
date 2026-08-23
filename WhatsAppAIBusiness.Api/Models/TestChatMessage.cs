namespace WhatsAppAIBusiness.Api.Models;

public class TestChatMessage
{
    public int MessageId { get; set; }
    public int TenantId { get; set; }
    public string SenderType { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
}
