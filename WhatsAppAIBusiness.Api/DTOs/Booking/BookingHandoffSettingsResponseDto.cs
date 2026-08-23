namespace WhatsAppAIBusiness.Api.DTOs.Booking;

public class BookingHandoffSettingsResponseDto
{
    public bool IsEnabled { get; set; }
    public string ProviderName { get; set; } = "Business";
    public string? ServiceName { get; set; }
    public string BookingUrl { get; set; } = string.Empty;
}

