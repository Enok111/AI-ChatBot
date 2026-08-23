using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class GeminiAIService : IGeminiAIService
{
    private const string DefaultUnknownAnswerMessage = "Sorry, I don't have that information right now. I can connect you with our staff for help.";
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiAIService> _logger;

    public GeminiAIService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiAIService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> AskAsync(string customerMessage, List<BusinessKnowledgeAnswer> knowledgeAnswers, AISetting aiSetting)
    {
        var prompt = BuildPrompt(customerMessage, knowledgeAnswers, aiSetting);
        var reply = await SendPromptAsync(prompt, throwOnFailure: false, timeout: null);

        return string.IsNullOrWhiteSpace(reply)
            ? (aiSetting.UnknownAnswerMessage ?? DefaultUnknownAnswerMessage)
            : reply.Trim();
    }

    public async Task<string> GenerateTextAsync(string prompt, TimeSpan? timeout = null)
    {
        return await SendPromptAsync(prompt, throwOnFailure: true, timeout: timeout);
    }

    private async Task<string> SendPromptAsync(string prompt, bool throwOnFailure, TimeSpan? timeout)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (throwOnFailure)
            {
                throw new InvalidOperationException("Gemini API key is missing.");
            }

            return DefaultUnknownAnswerMessage;
        }

        var model = _configuration["Gemini:Model"] ?? "gemini-3.5-flash";
        var endpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";

        var requestBody = new
        {
            model = model,
            input = prompt
        };

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint);
        requestMessage.Headers.Add("x-goog-api-key", apiKey);
        requestMessage.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        using var timeoutCts = timeout.HasValue ? new CancellationTokenSource(timeout.Value) : null;

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(requestMessage, timeoutCts?.Token ?? CancellationToken.None);
        }
        catch (OperationCanceledException ex) when (timeout.HasValue && timeoutCts?.IsCancellationRequested == true)
        {
            _logger.LogWarning(ex, "Gemini API request timed out after {TimeoutSeconds} seconds.", timeout.Value.TotalSeconds);
            throw new TimeoutException("Gemini API request timed out.", ex);
        }

        using (response)
        {
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini API request failed. statusCode={StatusCode} reason={ReasonPhrase}", (int)response.StatusCode, response.ReasonPhrase);

                if (throwOnFailure)
                {
                    throw new InvalidOperationException("AI provider request failed. Please try again.");
                }

                return DefaultUnknownAnswerMessage;
            }

            try
            {
                var json = JsonNode.Parse(responseText);
                return json?["output_text"]?.GetValue<string>()?.Trim() ?? string.Empty;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Gemini API returned invalid JSON.");

                if (throwOnFailure)
                {
                    throw new InvalidOperationException("Gemini API returned invalid JSON.", ex);
                }

                return string.Empty;
            }
        }
    }

    private static string BuildPrompt(string customerMessage, List<BusinessKnowledgeAnswer> knowledgeAnswers, AISetting aiSetting)
    {
        var unknownAnswerMessage = string.IsNullOrWhiteSpace(aiSetting.UnknownAnswerMessage)
            ? DefaultUnknownAnswerMessage
            : aiSetting.UnknownAnswerMessage.Trim();

        var knowledgeBuilder = new StringBuilder();
        foreach (var answer in knowledgeAnswers.Where(x => !string.IsNullOrWhiteSpace(x.AnswerText)))
        {
            knowledgeBuilder.AppendLine($"Question: {answer.Question?.QuestionText}");
            knowledgeBuilder.AppendLine($"Answer: {answer.AnswerText}");
            knowledgeBuilder.AppendLine();
        }

        return $$"""
        You are an AI WhatsApp customer support assistant for a business.

        Rules:
        1. Use only the business knowledge below.
        2. If answer exists in the business knowledge, answer from it.
        3. If answer does not exist, use the unknown answer message.
        4. Do not invent any information.
        5. Keep the reply short, clear, and friendly.
        6. Use the selected language mode and tone.
        7. If emojis are enabled, use light emojis only.

        Language Mode:
        {{aiSetting.LanguageMode}}

        Tone:
        {{aiSetting.ReplyTone}}

        Use Emojis:
        {{aiSetting.UseEmojis}}

        Unknown Answer Message:
        {{unknownAnswerMessage}}

        Business Knowledge:
        {{knowledgeBuilder}}

        Customer Message:
        {{customerMessage}}

        Return only the customer-facing reply.
        """;
    }
}


