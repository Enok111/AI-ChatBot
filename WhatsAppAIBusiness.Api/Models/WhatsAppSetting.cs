namespace WhatsAppAIBusiness.Api.Models;

public class WhatsAppSetting
{
    public int WhatsAppSettingId { get; set; }
    public int TenantId { get; set; }
    public string PhoneNumberId { get; set; } = string.Empty;
    public string? WhatsAppBusinessAccountId { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string VerifyToken { get; set; } = string.Empty;
    public string? WebhookUrl { get; set; }
    public bool IsConnected { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}
