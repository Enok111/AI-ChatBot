using WhatsAppAIBusiness.Api.DTOs.Knowledge;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IBusinessKnowledgeService
{
    Task<List<QuestionResponseDto>> GetActiveQuestionsAsync();
    Task<List<QuestionResponseDto>> GetActiveQuestionsAsync(int tenantId);
    Task SaveAnswersAsync(int tenantId, List<SaveAnswerDto> answers);
    Task<List<AnswerResponseDto>> GetAnswersAsync(int tenantId);
    Task<object> GetProgressAsync(int tenantId);
}
