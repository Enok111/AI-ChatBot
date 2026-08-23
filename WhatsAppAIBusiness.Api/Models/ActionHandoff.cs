namespace WhatsAppAIBusiness.Api.Models;

public class ActionHandoff
{
    public int ActionHandoffId { get; set; }
    public int TenantId { get; set; }
    public string ActionType { get; set; } = "Booking";
    public string Label { get; set; } = string.Empty;
    public string? ServiceName { get; set; }
    public string ActionUrl { get; set; } = string.Empty;
    public string? TriggerKeywords { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}
