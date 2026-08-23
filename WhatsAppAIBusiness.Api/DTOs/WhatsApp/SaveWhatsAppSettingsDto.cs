namespace WhatsAppAIBusiness.Api.DTOs.WhatsApp;

public class SaveWhatsAppSettingsDto
{
    public string PhoneNumberId { get; set; } = string.Empty;
    public string? WhatsAppBusinessAccountId { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string VerifyToken { get; set; } = string.Empty;
    public string? WebhookUrl { get; set; }
    public bool? IsConnected { get; set; }
}
