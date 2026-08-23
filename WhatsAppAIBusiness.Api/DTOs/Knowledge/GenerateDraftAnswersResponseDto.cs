namespace WhatsAppAIBusiness.Api.DTOs.Knowledge;

public class GenerateDraftAnswersResponseDto
{
    public string Message { get; set; } = string.Empty;
    public List<GeneratedDraftAnswerDto> Answers { get; set; } = new();
}
