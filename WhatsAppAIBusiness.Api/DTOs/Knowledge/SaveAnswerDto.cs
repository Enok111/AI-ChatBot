using System.ComponentModel.DataAnnotations;

namespace WhatsAppAIBusiness.Api.DTOs.Knowledge;

public class SaveAnswerDto
{
    [Required]
    public int QuestionId { get; set; }

    [MaxLength(8000)]
    public string? AnswerText { get; set; }
}
