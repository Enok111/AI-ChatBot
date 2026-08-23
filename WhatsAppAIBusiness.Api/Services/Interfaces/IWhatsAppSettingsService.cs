using WhatsAppAIBusiness.Api.DTOs.WhatsApp;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IWhatsAppSettingsService
{
    Task<WhatsAppSettingsResponseDto> GetSettingsAsync(int tenantId);
    Task<WhatsAppSettingsResponseDto> SaveOrUpdateSettingsAsync(int tenantId, SaveWhatsAppSettingsDto dto);
}
