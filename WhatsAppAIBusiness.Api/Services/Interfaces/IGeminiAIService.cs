using WhatsAppAIBusiness.Api.Models;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IGeminiAIService
{
    Task<string> AskAsync(string customerMessage, List<BusinessKnowledgeAnswer> knowledgeAnswers, AISetting aiSetting);
    Task<string> GenerateTextAsync(string prompt, TimeSpan? timeout = null);
}
