using WhatsAppAIBusiness.Api.DTOs.MenuOptions;
using WhatsAppAIBusiness.Api.Models;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IMenuOptionService
{
    Task<List<MenuOptionDto>> GetOrCreateAsync(int tenantId);
    Task<List<TenantMenuOption>> GetOrCreateEnabledOptionsAsync(int tenantId);
    Task<List<MenuOptionDto>> SaveAsync(int tenantId, List<MenuOptionDto> options);
    Task<List<MenuOptionDto>> ResetDefaultsAsync(int tenantId);
}
