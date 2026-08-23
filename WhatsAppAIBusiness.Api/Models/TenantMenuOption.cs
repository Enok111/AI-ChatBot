namespace WhatsAppAIBusiness.Api.Models;

public class TenantMenuOption
{
    public int MenuOptionId { get; set; }
    public int TenantId { get; set; }
    public int OptionNumber { get; set; }
    public string OptionTitle { get; set; } = string.Empty;
    public string? Emoji { get; set; }
    public string? Keywords { get; set; }
    public string ReplyMessage { get; set; } = string.Empty;
    public string? ActionType { get; set; }
    public string? ActionUrl { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}
