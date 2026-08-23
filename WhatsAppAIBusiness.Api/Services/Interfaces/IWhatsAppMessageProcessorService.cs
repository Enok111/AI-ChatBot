using System.Text.Json;

namespace WhatsAppAIBusiness.Api.Services.Interfaces;

public interface IWhatsAppMessageProcessorService
{
    Task ProcessIncomingWebhookAsync(JsonElement payload);
}