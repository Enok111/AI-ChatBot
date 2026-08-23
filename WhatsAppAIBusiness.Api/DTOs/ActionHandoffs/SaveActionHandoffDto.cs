namespace WhatsAppAIBusiness.Api.DTOs.ActionHandoffs;

public class SaveActionHandoffDto
{
    public int? ActionHandoffId { get; set; }
    public string ActionType { get; set; } = "Booking";
    public string Label { get; set; } = string.Empty;
    public string? ServiceName { get; set; }
    public string ActionUrl { get; set; } = string.Empty;
    public string? TriggerKeywords { get; set; }
    public bool IsEnabled { get; set; }
}
