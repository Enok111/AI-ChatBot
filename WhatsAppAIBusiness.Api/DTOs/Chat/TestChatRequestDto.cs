using System.ComponentModel.DataAnnotations;

namespace WhatsAppAIBusiness.Api.DTOs.Chat;

public class TestChatRequestDto
{
    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;
}
