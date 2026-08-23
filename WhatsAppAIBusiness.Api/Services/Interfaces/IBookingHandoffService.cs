using WhatsAppAIBusiness.Api.DTOs.Booking;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IBookingHandoffService
{
    Task<BookingHandoffSettingsResponseDto> GetSettingsAsync(int tenantId);
    Task<BookingHandoffSettingsResponseDto> SaveOrUpdateSettingsAsync(int tenantId, SaveBookingHandoffSettingsDto dto);
    Task<string?> TryBuildReplyAsync(int tenantId, string customerMessage);
}
