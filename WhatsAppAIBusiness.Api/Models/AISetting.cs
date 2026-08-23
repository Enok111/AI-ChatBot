namespace WhatsAppAIBusiness.Api.Models;

public class AISetting
{
    public int AISettingId { get; set; }
    public int TenantId { get; set; }
    public string LanguageMode { get; set; } = "Tamil-English";
    public string ReplyTone { get; set; } = "Friendly";
    public bool UseEmojis { get; set; } = true;
    public string? UnknownAnswerMessage { get; set; }
    public string? WelcomeMessage { get; set; }

    public Tenant? Tenant { get; set; }
}
