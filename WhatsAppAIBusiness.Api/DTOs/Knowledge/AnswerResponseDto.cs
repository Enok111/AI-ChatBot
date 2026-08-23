namespace WhatsAppAIBusiness.Api.DTOs.Knowledge;

public class AnswerResponseDto
{
    public int AnswerId { get; set; }
    public int QuestionId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public string? AnswerText { get; set; }
    public DateTime UpdatedAt { get; set; }
}
