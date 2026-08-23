namespace WhatsAppAIBusiness.Api.DTOs.Tenants;

public class TenantBusinessSetupResponseDto
{
    public int TenantId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string? BusinessType { get; set; }
    public string? Industry { get; set; }
    public string? BusinessDescription { get; set; }
    public string SetupStatus { get; set; } = "Manual";
}
