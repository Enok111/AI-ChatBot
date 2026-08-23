namespace WhatsAppAIBusiness.Api.Models;

public class WhatsAppCustomer
{
    public int WhatsAppCustomerId { get; set; }
    public int TenantId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? ProfileName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public ICollection<WhatsAppConversation> Conversations { get; set; } = new List<WhatsAppConversation>();
}