namespace WhatsAppAIBusiness.Api.Models;

public class Tenant
{
    public int TenantId { get; set; }
    public int UserId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string? BusinessType { get; set; }
    public string? Industry { get; set; }
    public string? BusinessDescription { get; set; }
    public string? SetupStatus { get; set; }
    public string? ContactNumber { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public AISetting? AISetting { get; set; }
    public WhatsAppSetting? WhatsAppSetting { get; set; }
    public TenantBookingHandoffSetting? BookingHandoffSetting { get; set; }
    public TenantBusinessProfile? BusinessProfile { get; set; }
    public ICollection<BusinessKnowledgeAnswer> BusinessKnowledgeAnswers { get; set; } = new List<BusinessKnowledgeAnswer>();
    public ICollection<TestChatMessage> TestChatMessages { get; set; } = new List<TestChatMessage>();
    public ICollection<WhatsAppCustomer> WhatsAppCustomers { get; set; } = new List<WhatsAppCustomer>();
    public ICollection<WhatsAppConversation> WhatsAppConversations { get; set; } = new List<WhatsAppConversation>();
    public ICollection<WhatsAppMessage> WhatsAppMessages { get; set; } = new List<WhatsAppMessage>();
    public ICollection<ActionHandoff> ActionHandoffs { get; set; } = new List<ActionHandoff>();
    public ICollection<TenantMenuOption> MenuOptions { get; set; } = new List<TenantMenuOption>();
    public ICollection<CustomerConversationState> CustomerConversationStates { get; set; } = new List<CustomerConversationState>();
}




