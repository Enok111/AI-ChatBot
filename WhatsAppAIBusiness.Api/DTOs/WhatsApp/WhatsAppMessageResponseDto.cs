namespace WhatsAppAIBusiness.Api.DTOs.WhatsApp;

public class WhatsAppMessageResponseDto
{
    public string CustomerPhoneNumber { get; set; } = string.Empty;
    public string? ProfileName { get; set; }
    public string Direction { get; set; } = string.Empty;
    public string SenderType { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}