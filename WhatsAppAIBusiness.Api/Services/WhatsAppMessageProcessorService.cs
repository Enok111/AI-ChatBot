using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.WhatsApp;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class WhatsAppMessageProcessorService : IWhatsAppMessageProcessorService
{
    private const string TextOnlyMessage = "😊 Please type your question or choose one of the available options.";
    private const string DefaultUnknownAnswerMessage = "Sorry, I don't have that information right now. I can connect you with our staff for help.";
    private readonly AppDbContext _dbContext;
    private readonly IAIBusinessReplyService _aiBusinessReplyService;
    private readonly IWhatsAppCloudService _whatsAppCloudService;
    private readonly ILogger<WhatsAppMessageProcessorService> _logger;

    public WhatsAppMessageProcessorService(AppDbContext dbContext, IAIBusinessReplyService aiBusinessReplyService, IWhatsAppCloudService whatsAppCloudService, ILogger<WhatsAppMessageProcessorService> logger)
    {
        _dbContext = dbContext;
        _aiBusinessReplyService = aiBusinessReplyService;
        _whatsAppCloudService = whatsAppCloudService;
        _logger = logger;
    }

    public async Task ProcessIncomingWebhookAsync(JsonElement payload)
    {
        var processedMessage = false;
        var processedStatus = false;

        foreach (var entry in EnumerateArrayProperty(payload, "entry"))
        {
            foreach (var change in EnumerateArrayProperty(entry, "changes"))
            {
                if (!TryGetProperty(change, "value", out var value)) continue;

                if (!TryGetNestedString(value, out var phoneNumberId, "metadata", "phone_number_id"))
                {
                    _logger.LogWarning("WhatsApp webhook ignored because metadata.phone_number_id was missing.");
                    LogWebhookProcessing(false, null, null, null, false, false);
                    continue;
                }

                if (TryGetProperty(value, "statuses", out var statusesElement) && statusesElement.ValueKind == JsonValueKind.Array)
                {
                    processedStatus = true;
                    _logger.LogInformation("WhatsApp status update received. phoneNumberId={PhoneNumberId} statusCount={StatusCount}", phoneNumberId, statusesElement.GetArrayLength());
                }

                if (!TryGetProperty(value, "messages", out var messagesElement) || messagesElement.ValueKind != JsonValueKind.Array)
                {
                    if (!processedStatus) _logger.LogInformation("WhatsApp webhook contained no incoming messages. phoneNumberId={PhoneNumberId}", phoneNumberId);
                    LogWebhookProcessing(true, null, null, null, false, false);
                    continue;
                }

                var settings = await _dbContext.WhatsAppSettings.FirstOrDefaultAsync(x => x.PhoneNumberId == phoneNumberId && x.IsConnected);
                if (settings is null)
                {
                    _logger.LogWarning("WhatsApp tenant not found for connected phoneNumberId={PhoneNumberId}", phoneNumberId);
                    LogWebhookProcessing(true, null, null, null, false, false);
                    continue;
                }

                var profileName = GetFirstContactProfileName(value);
                foreach (var message in messagesElement.EnumerateArray())
                {
                    processedMessage = true;
                    await ProcessMessageAsync(settings, message, profileName);
                }
            }
        }

        if (!processedMessage && !processedStatus)
        {
            _logger.LogInformation("WhatsApp webhook did not contain incoming customer messages.");
        }
    }

    private async Task ProcessMessageAsync(WhatsAppSetting settings, JsonElement message, string? profileName)
    {
        var tenantId = settings.TenantId;
        var messageType = GetStringProperty(message, "type") ?? string.Empty;
        var incomingMetaMessageId = GetStringProperty(message, "id");
        var recipientPhone = GetStringProperty(message, "from");

        if (string.IsNullOrWhiteSpace(recipientPhone))
        {
            _logger.LogWarning("WhatsApp webhook ignored because messages[0].from was missing. tenantId={TenantId}", tenantId);
            LogWebhookProcessing(true, tenantId, null, messageType, false, false);
            return;
        }

        var incoming = ExtractIncomingMessage(message, messageType);
        var incomingText = incoming.MessageText ?? string.Empty;
        _logger.LogInformation("WhatsApp incoming message. tenantId={TenantId} phoneNumberId={PhoneNumberId} recipientPhoneReceived={RecipientPhoneReceived} messageType={MessageType} messageLength={MessageLength} incomingMetaMessageId={IncomingMetaMessageId}", tenantId, settings.PhoneNumberId, !string.IsNullOrWhiteSpace(recipientPhone), messageType, incomingText.Length, incomingMetaMessageId);

        try
        {
            var customer = await GetOrCreateCustomerAsync(tenantId, recipientPhone, profileName);
            var conversation = await GetOrCreateOpenConversationAsync(tenantId, customer.WhatsAppCustomerId);
            var now = DateTime.UtcNow;

            _dbContext.WhatsAppMessages.Add(new WhatsAppMessage
            {
                TenantId = tenantId,
                WhatsAppConversationId = conversation.WhatsAppConversationId,
                Direction = "Incoming",
                SenderType = "Customer",
                MessageText = incomingText,
                MetaMessageId = incomingMetaMessageId,
                CreatedAt = now
            });
            conversation.LastMessageAt = now;
            await _dbContext.SaveChangesAsync();

            var replyText = incoming.CanUseAiReply
                ? await GenerateAiReplyAsync(tenantId, incomingText, recipientPhone)
                : TextOnlyMessage;

            _logger.LogInformation("WhatsApp message status. tenantId={TenantId} source={Source} messageRoute={MessageRoute} actionHandoffMatched={ActionHandoffMatched} messageStatus={MessageStatus}", tenantId, "WHATSAPP", "AI_REPLY", false, "Generated");

            WhatsAppSendResultDto? sendResult = null;
            try
            {
                sendResult = await _whatsAppCloudService.SendTextMessageAsync(settings.PhoneNumberId, settings.AccessToken, recipientPhone, replyText);
                LogMetaSendResult(tenantId, sendResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "WhatsApp message status. tenantId={TenantId} source={Source} messageRoute={MessageRoute} actionHandoffMatched={ActionHandoffMatched} messageStatus={MessageStatus}", tenantId, "WHATSAPP", "META_SEND", false, "Failed");
            }

            _dbContext.WhatsAppMessages.Add(new WhatsAppMessage
            {
                TenantId = tenantId,
                WhatsAppConversationId = conversation.WhatsAppConversationId,
                Direction = "Outgoing",
                SenderType = "AI",
                MessageText = replyText,
                MetaMessageId = sendResult?.Success == true ? sendResult.MetaMessageId : null,
                CreatedAt = DateTime.UtcNow
            });
            conversation.LastMessageAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            LogWebhookProcessing(true, tenantId, recipientPhone, messageType, !string.IsNullOrWhiteSpace(replyText), sendResult?.Success == true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing WhatsApp message. tenantId={TenantId} phoneNumberId={PhoneNumberId}", tenantId, settings.PhoneNumberId);
        }
    }

    private async Task<string> GenerateAiReplyAsync(int tenantId, string incomingMessageText, string customerPhone)
    {
        try
        {
            var reply = await _aiBusinessReplyService.GenerateTenantReplyAsync(tenantId, incomingMessageText, "WHATSAPP", customerPhone);
            return string.IsNullOrWhiteSpace(reply) ? DefaultUnknownAnswerMessage : reply.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating WhatsApp AI reply. tenantId={TenantId}", tenantId);
            return DefaultUnknownAnswerMessage;
        }
    }

    private void LogMetaSendResult(int tenantId, WhatsAppSendResultDto sendResult)
    {
        var messageStatus = sendResult.Success ? "Sent" : "Failed";
        _logger.LogInformation("WhatsApp message status. tenantId={TenantId} source={Source} messageRoute={MessageRoute} actionHandoffMatched={ActionHandoffMatched} messageStatus={MessageStatus} metaStatusCode={MetaStatusCode} metaMessageId={MetaMessageId}", tenantId, "WHATSAPP", "META_SEND", false, messageStatus, sendResult.StatusCode, sendResult.MetaMessageId);
    }

    private async Task<WhatsAppCustomer> GetOrCreateCustomerAsync(int tenantId, string phoneNumber, string? profileName)
    {
        var customer = await _dbContext.WhatsAppCustomers.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.PhoneNumber == phoneNumber);
        if (customer is null)
        {
            customer = new WhatsAppCustomer { TenantId = tenantId, PhoneNumber = phoneNumber, ProfileName = string.IsNullOrWhiteSpace(profileName) ? null : profileName.Trim(), CreatedAt = DateTime.UtcNow };
            _dbContext.WhatsAppCustomers.Add(customer);
            await _dbContext.SaveChangesAsync();
        }
        else if (!string.IsNullOrWhiteSpace(profileName) && customer.ProfileName != profileName.Trim())
        {
            customer.ProfileName = profileName.Trim();
            await _dbContext.SaveChangesAsync();
        }
        return customer;
    }

    private async Task<WhatsAppConversation> GetOrCreateOpenConversationAsync(int tenantId, int customerId)
    {
        var conversation = await _dbContext.WhatsAppConversations.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.WhatsAppCustomerId == customerId && x.Status == "Open");
        if (conversation is not null) return conversation;
        conversation = new WhatsAppConversation { TenantId = tenantId, WhatsAppCustomerId = customerId, Status = "Open", CreatedAt = DateTime.UtcNow };
        _dbContext.WhatsAppConversations.Add(conversation);
        await _dbContext.SaveChangesAsync();
        return conversation;
    }

    private void LogWebhookProcessing(bool phoneNumberIdFound, int? tenantId, string? customerPhoneNumber, string? messageType, bool aiReplyGenerated, bool whatsAppSendSuccess)
    {
        _logger.LogInformation("WhatsApp webhook processing: phoneNumberIdFound={PhoneNumberIdFound}, tenantId={TenantId}, customerPhoneNumberReceived={CustomerPhoneNumberReceived}, customerMessageType={CustomerMessageType}, aiReplyGenerated={AIReplyGenerated}, whatsAppSendSuccess={WhatsAppSendSuccess}", phoneNumberIdFound, tenantId, !string.IsNullOrWhiteSpace(customerPhoneNumber), messageType, aiReplyGenerated, whatsAppSendSuccess);
    }

    private static IncomingWhatsAppMessage ExtractIncomingMessage(JsonElement message, string messageType)
    {
        if (messageType == "text" && TryGetNestedString(message, out var textBody, "text", "body")) return new IncomingWhatsAppMessage(textBody.Trim(), true);
        if (messageType == "interactive")
        {
            if (TryGetNestedString(message, out var buttonReplyTitle, "interactive", "button_reply", "title")) return new IncomingWhatsAppMessage(buttonReplyTitle.Trim(), true);
            if (TryGetNestedString(message, out var buttonReplyId, "interactive", "button_reply", "id")) return new IncomingWhatsAppMessage(buttonReplyId.Trim(), true);
            if (TryGetNestedString(message, out var listReplyTitle, "interactive", "list_reply", "title")) return new IncomingWhatsAppMessage(listReplyTitle.Trim(), true);
            if (TryGetNestedString(message, out var listReplyId, "interactive", "list_reply", "id")) return new IncomingWhatsAppMessage(listReplyId.Trim(), true);
        }
        return new IncomingWhatsAppMessage($"[{messageType} message]", false);
    }

    private static string? GetFirstContactProfileName(JsonElement value)
    {
        foreach (var contact in EnumerateArrayProperty(value, "contacts"))
        {
            if (TryGetNestedString(contact, out var profileName, "profile", "name")) return profileName;
        }
        return null;
    }

    private static IEnumerable<JsonElement> EnumerateArrayProperty(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var arrayElement) || arrayElement.ValueKind != JsonValueKind.Array) yield break;
        foreach (var item in arrayElement.EnumerateArray()) yield return item;
    }

    private static bool TryGetNestedString(JsonElement element, out string value, params string[] path)
    {
        value = string.Empty;
        var current = element;
        foreach (var propertyName in path)
        {
            if (!TryGetProperty(current, propertyName, out current)) return false;
        }
        if (current.ValueKind != JsonValueKind.String) return false;
        value = current.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static string? GetStringProperty(JsonElement element, string propertyName)
    {
        return TryGetProperty(element, propertyName, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }

    private static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement property)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(propertyName, out property)) return true;
        property = default;
        return false;
    }

    private sealed record IncomingWhatsAppMessage(string MessageText, bool CanUseAiReply);
}




