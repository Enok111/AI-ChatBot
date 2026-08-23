namespace WhatsAppAIBusiness.Api.Models;

public class TenantFlowCustomization
{
    public int CustomizationId { get; set; }
    public int TenantId { get; set; }
    public string Industry { get; set; } = string.Empty;
    public int OptionNumber { get; set; }
    public string FlowKey { get; set; } = string.Empty;
    public string? CustomBotQuestion { get; set; }
    public string? CustomFinalMessage { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}
