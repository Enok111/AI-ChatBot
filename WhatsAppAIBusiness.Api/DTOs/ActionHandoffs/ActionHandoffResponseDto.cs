namespace WhatsAppAIBusiness.Api.DTOs.ActionHandoffs;

public class ActionHandoffResponseDto
{
    public int ActionHandoffId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? ServiceName { get; set; }
    public string ActionUrl { get; set; } = string.Empty;
    public string? TriggerKeywords { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
