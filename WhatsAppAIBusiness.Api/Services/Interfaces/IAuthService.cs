using WhatsAppAIBusiness.Api.DTOs.Auth;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> CreateSuperAdminAsync(CreateSuperAdminDto dto);
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
}
