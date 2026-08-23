using WhatsAppAIBusiness.Api.DTOs.Tenants;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface ITenantService
{
    Task<TenantResponseDto> CreateTenantAsync(CreateTenantDto dto);
    Task<List<TenantResponseDto>> GetTenantsAsync();
    Task<TenantResponseDto?> GetTenantAsync(int tenantId);
    Task<TenantResponseDto?> UpdateTenantStatusAsync(int tenantId, bool isActive);
}
