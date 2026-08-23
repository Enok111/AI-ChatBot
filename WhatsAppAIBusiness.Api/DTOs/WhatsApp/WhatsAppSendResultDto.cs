namespace WhatsAppAIBusiness.Api.DTOs.WhatsApp;

public class WhatsAppSendResultDto
{
    public bool Success { get; set; }
    public string? MetaMessageId { get; set; }
    public int StatusCode { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
    public string ErrorBody { get; set; } = string.Empty;
}
