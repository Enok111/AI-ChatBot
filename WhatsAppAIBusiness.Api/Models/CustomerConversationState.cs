namespace WhatsAppAIBusiness.Api.Models;

public class CustomerConversationState
{
    public int StateId { get; set; }
    public int TenantId { get; set; }
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CurrentIntent { get; set; }
    public int? CurrentOptionNumber { get; set; }
    public string? CurrentStep { get; set; }
    public string? CurrentFlowKey { get; set; }
    public int? LastMenuOptionNumber { get; set; }
    public string? LastMenuOptionTitle { get; set; }
    public string? LastUserMessage { get; set; }
    public string? LastBotReply { get; set; }
    public string? CollectedDataJson { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}



