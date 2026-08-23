namespace WhatsAppAIBusiness.Api.DTOs.MenuOptions;

public class MenuOptionDto
{
    public int MenuOptionId { get; set; }
    public int OptionNumber { get; set; }
    public string OptionTitle { get; set; } = string.Empty;
    public string? Emoji { get; set; }
    public string? Keywords { get; set; }
    public string ReplyMessage { get; set; } = string.Empty;
    public string? ActionType { get; set; }
    public string? ActionUrl { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int DisplayOrder { get; set; }
}
