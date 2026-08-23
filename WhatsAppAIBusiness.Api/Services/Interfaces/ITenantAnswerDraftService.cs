using WhatsAppAIBusiness.Api.DTOs.Knowledge;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface ITenantAnswerDraftService
{
    Task<GenerateDraftAnswersResponseDto> GenerateDraftAnswersAsync(int tenantId, GenerateDraftAnswersRequestDto request);
}
