using WhatsAppAIBusiness.Api.DTOs.ActionHandoffs;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IActionHandoffService
{
    Task<List<ActionHandoffResponseDto>> GetSettingsAsync(int tenantId);
    Task<ActionHandoffResponseDto> SaveOrUpdateAsync(int tenantId, SaveActionHandoffDto dto);
}
