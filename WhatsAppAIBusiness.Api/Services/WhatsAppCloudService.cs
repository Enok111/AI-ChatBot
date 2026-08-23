using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WhatsAppAIBusiness.Api.DTOs.WhatsApp;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class WhatsAppCloudService : IWhatsAppCloudService
{
    private readonly HttpClient _httpClient;

    public WhatsAppCloudService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<WhatsAppSendResultDto> SendTextMessageAsync(
        string phoneNumberId,
        string accessToken,
        string toPhoneNumber,
        string message)
    {
        var requestUrl = $"https://graph.facebook.com/v25.0/{Uri.EscapeDataString(phoneNumberId)}/messages";
        var requestBody = new
        {
            messaging_product = "whatsapp",
            to = toPhoneNumber,
            type = "text",
            text = new
            {
                body = message
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();
        var metaMessageId = TryExtractMetaMessageId(responseBody);
        var success = response.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(metaMessageId);

        return new WhatsAppSendResultDto
        {
            Success = success,
            MetaMessageId = metaMessageId,
            StatusCode = (int)response.StatusCode,
            ResponseBody = string.Empty,
            ErrorBody = success ? string.Empty : "Meta send failed. Check server logs/status code."
        };
    }

    private static string? TryExtractMetaMessageId(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            if (document.RootElement.TryGetProperty("messages", out var messages)
                && messages.ValueKind == JsonValueKind.Array
                && messages.GetArrayLength() > 0
                && messages[0].TryGetProperty("id", out var idElement)
                && idElement.ValueKind == JsonValueKind.String)
            {
                return idElement.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }
}

