namespace WhatsAppAIBusiness.Api.DTOs.WhatsApp;

public class SendTestWhatsAppMessageDto
{
    public string ToPhoneNumber { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
