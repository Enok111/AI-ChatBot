namespace WhatsAppAIBusiness.Api.Models;

public class TenantBookingHandoffSetting
{
    public int TenantBookingHandoffSettingsId { get; set; }
    public int TenantId { get; set; }
    public bool IsEnabled { get; set; }
    public string ProviderName { get; set; } = "Business";
    public string? ServiceName { get; set; }
    public string BookingUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}

