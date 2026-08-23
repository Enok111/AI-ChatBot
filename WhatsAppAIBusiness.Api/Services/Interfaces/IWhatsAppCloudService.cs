using WhatsAppAIBusiness.Api.DTOs.WhatsApp;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IWhatsAppCloudService
{
    Task<WhatsAppSendResultDto> SendTextMessageAsync(
        string phoneNumberId,
        string accessToken,
        string toPhoneNumber,
        string message);
}
