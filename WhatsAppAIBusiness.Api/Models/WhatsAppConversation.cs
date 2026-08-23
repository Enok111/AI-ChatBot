namespace WhatsAppAIBusiness.Api.Models;

public class WhatsAppConversation
{
    public int WhatsAppConversationId { get; set; }
    public int TenantId { get; set; }
    public int WhatsAppCustomerId { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public WhatsAppCustomer? WhatsAppCustomer { get; set; }
    public ICollection<WhatsAppMessage> Messages { get; set; } = new List<WhatsAppMessage>();
}