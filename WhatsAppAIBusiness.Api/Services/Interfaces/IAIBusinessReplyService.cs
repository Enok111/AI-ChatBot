namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IAIBusinessReplyService
{
    Task<string> GenerateReplyAsync(int tenantId, string customerMessage);
    Task<string> GenerateTenantReplyAsync(int tenantId, string messageText);
    Task<string> GenerateTenantReplyAsync(int tenantId, string messageText, string source);
    Task<string> GenerateTenantReplyAsync(int tenantId, string messageText, string source, string? customerPhone);
}

