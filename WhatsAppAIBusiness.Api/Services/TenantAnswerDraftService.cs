using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Knowledge;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class TenantAnswerDraftService : ITenantAnswerDraftService
{
    private const int FallbackQuestionChunkSize = 25;
    private static readonly TimeSpan GeminiGenerationTimeout = TimeSpan.FromSeconds(90);
    private const string MissingInformationAnswer = "This information is not available right now.";
    private readonly AppDbContext _dbContext;
    private readonly IGeminiAIService _geminiAIService;
    private readonly IBusinessKnowledgeService _businessKnowledgeService;
    private readonly ILogger<TenantAnswerDraftService> _logger;

    public TenantAnswerDraftService(
        AppDbContext dbContext,
        IGeminiAIService geminiAIService,
        IBusinessKnowledgeService businessKnowledgeService,
        ILogger<TenantAnswerDraftService> logger)
    {
        _dbContext = dbContext;
        _geminiAIService = geminiAIService;
        _businessKnowledgeService = businessKnowledgeService;
        _logger = logger;
    }

    public async Task<GenerateDraftAnswersResponseDto> GenerateDraftAnswersAsync(int tenantId, GenerateDraftAnswersRequestDto request)
    {
        var totalStopwatch = Stopwatch.StartNew();

        var activeQuestions = (await _businessKnowledgeService.GetActiveQuestionsAsync(tenantId))
            .OrderBy(x => x.DisplayOrder)
            .Select(x => new DraftQuestion(x.QuestionId, x.QuestionText))
            .ToList();

        if (activeQuestions.Count == 0)
        {
            throw new InvalidOperationException("No business questions found.");
        }

        var answeredQuestionIds = await _dbContext.BusinessKnowledgeAnswers
            .Where(x => x.TenantId == tenantId && !string.IsNullOrWhiteSpace(x.AnswerText))
            .Select(x => x.QuestionId)
            .ToListAsync();

        var answeredSet = answeredQuestionIds.ToHashSet();
        var targetQuestions = request.OverwriteExisting
            ? activeQuestions
            : activeQuestions.Where(x => !answeredSet.Contains(x.QuestionId)).ToList();

        _logger.LogInformation(
            "Generating draft answers started. tenantId={TenantId} totalQuestions={TotalQuestions} toGenerate={ToGenerate}",
            tenantId,
            activeQuestions.Count,
            targetQuestions.Count);

        if (targetQuestions.Count == 0)
        {
            totalStopwatch.Stop();
            _logger.LogInformation("Generate draft completed. totalElapsedMs={TotalElapsedMs}", totalStopwatch.ElapsedMilliseconds);

            return new GenerateDraftAnswersResponseDto
            {
                Message = "All questions already have answers. Enable overwrite to regenerate.",
                Answers = new List<GeneratedDraftAnswerDto>()
            };
        }

        try
        {
            var answers = await GenerateAllAtOnceAsync(request, targetQuestions);
            totalStopwatch.Stop();
            _logger.LogInformation("Generate draft completed. totalElapsedMs={TotalElapsedMs}", totalStopwatch.ElapsedMilliseconds);

            return CreateSuccessResponse(answers);
        }
        catch (TimeoutException ex)
        {
            totalStopwatch.Stop();
            _logger.LogWarning(ex, "Gemini draft answer generation timed out. tenantId={TenantId} totalElapsedMs={TotalElapsedMs}", tenantId, totalStopwatch.ElapsedMilliseconds);

            return new GenerateDraftAnswersResponseDto
            {
                Message = "AI generation took too long. Please try again with fewer details or try again.",
                Answers = new List<GeneratedDraftAnswerDto>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Single Gemini draft generation failed. Falling back to chunks. tenantId={TenantId} toGenerate={ToGenerate}",
                tenantId,
                targetQuestions.Count);
        }

        try
        {
            var fallbackAnswers = await GenerateInChunksAsync(tenantId, request, targetQuestions);
            totalStopwatch.Stop();
            _logger.LogInformation("Generate draft completed. totalElapsedMs={TotalElapsedMs}", totalStopwatch.ElapsedMilliseconds);

            return CreateSuccessResponse(fallbackAnswers);
        }
        catch (TimeoutException ex)
        {
            totalStopwatch.Stop();
            _logger.LogWarning(ex, "Gemini fallback draft answer generation timed out. tenantId={TenantId} totalElapsedMs={TotalElapsedMs}", tenantId, totalStopwatch.ElapsedMilliseconds);

            return new GenerateDraftAnswersResponseDto
            {
                Message = "AI generation took too long. Please try again with fewer details or try again.",
                Answers = new List<GeneratedDraftAnswerDto>()
            };
        }
    }

    private async Task<List<GeneratedDraftAnswerDto>> GenerateAllAtOnceAsync(GenerateDraftAnswersRequestDto request, List<DraftQuestion> questions)
    {
        var geminiStopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Gemini call start. questionCount={QuestionCount}", questions.Count);

        var prompt = BuildPrompt(request, questions);
        var rawResponse = await _geminiAIService.GenerateTextAsync(prompt, GeminiGenerationTimeout);
        var parsedAnswers = ParseGeminiAnswers(rawResponse);
        var answers = MapAnswers(questions, parsedAnswers);

        geminiStopwatch.Stop();
        _logger.LogInformation("Gemini call end. elapsedMs={ElapsedMs} questionCount={QuestionCount}", geminiStopwatch.ElapsedMilliseconds, questions.Count);
        _logger.LogInformation("Gemini generation completed. elapsedMs={ElapsedMs}", geminiStopwatch.ElapsedMilliseconds);

        return answers;
    }

    private async Task<List<GeneratedDraftAnswerDto>> GenerateInChunksAsync(int tenantId, GenerateDraftAnswersRequestDto request, List<DraftQuestion> questions)
    {
        var geminiStopwatch = Stopwatch.StartNew();
        var allAnswers = new List<GeneratedDraftAnswerDto>();

        _logger.LogInformation("Gemini fallback generation started. questionCount={QuestionCount} chunkSize={ChunkSize}", questions.Count, FallbackQuestionChunkSize);

        foreach (var chunk in questions.Chunk(FallbackQuestionChunkSize))
        {
            var chunkQuestions = chunk.ToList();
            var chunkStopwatch = Stopwatch.StartNew();

            try
            {
                _logger.LogInformation("Gemini call start. questionCount={QuestionCount}", chunkQuestions.Count);
                var prompt = BuildPrompt(request, chunkQuestions);
                var rawResponse = await _geminiAIService.GenerateTextAsync(prompt, GeminiGenerationTimeout);
                var parsedAnswers = ParseGeminiAnswers(rawResponse);
                allAnswers.AddRange(MapAnswers(chunkQuestions, parsedAnswers));

                chunkStopwatch.Stop();
                _logger.LogInformation("Gemini call end. elapsedMs={ElapsedMs} questionCount={QuestionCount}", chunkStopwatch.ElapsedMilliseconds, chunkQuestions.Count);
            }
            catch (TimeoutException)
            {
                throw;
            }
            catch (Exception ex)
            {
                chunkStopwatch.Stop();
                _logger.LogError(
                    ex,
                    "Gemini draft answer generation failed for fallback chunk. tenantId={TenantId} firstQuestionId={FirstQuestionId} questionCount={QuestionCount} elapsedMs={ElapsedMs}",
                    tenantId,
                    chunkQuestions.FirstOrDefault()?.QuestionId,
                    chunkQuestions.Count,
                    chunkStopwatch.ElapsedMilliseconds);

                allAnswers.AddRange(CreateFallbackAnswers(chunkQuestions));
            }
        }

        geminiStopwatch.Stop();
        _logger.LogInformation("Gemini generation completed. elapsedMs={ElapsedMs}", geminiStopwatch.ElapsedMilliseconds);

        return allAnswers;
    }

    private static string BuildPrompt(GenerateDraftAnswersRequestDto request, List<DraftQuestion> questions)
    {
        var questionBuilder = new StringBuilder();
        foreach (var question in questions)
        {
            questionBuilder.AppendLine($"QuestionId: {question.QuestionId}");
            questionBuilder.AppendLine($"Question: {question.QuestionText}");
            questionBuilder.AppendLine();
        }

        return $$"""
        You are generating draft answers for a WhatsApp business customer support assistant.

        Rules:
        - Output a strict JSON array only.
        - No markdown.
        - No explanation.
        - No ```json fences.
        - Max 1 sentence per answer.
        - Keep each answer very short and WhatsApp-friendly.
        - Use only the provided business details.
        - Do not invent fake prices, addresses, phone numbers, delivery areas, offers, or policies.
        - If unknown, answer exactly: "{{MissingInformationAnswer}}"

        Business details:
        Business name: {{ValueOrNotProvided(request.BusinessName)}}
        Business type: {{ValueOrNotProvided(request.BusinessType)}}
        Location: {{ValueOrNotProvided(request.Location)}}
        Contact number: {{ValueOrNotProvided(request.ContactNumber)}}
        Opening hours: {{ValueOrNotProvided(request.OpeningHours)}}
        Main products or services: {{ValueOrNotProvided(request.MainProductsOrServices)}}
        Delivery info: {{ValueOrNotProvided(request.DeliveryInfo)}}
        Payment methods: {{ValueOrNotProvided(request.PaymentMethods)}}
        Extra notes: {{ValueOrNotProvided(request.ExtraNotes)}}

        Questions:
        {{questionBuilder}}

        Required JSON format:
        [
          {
            "questionId": 1,
            "answer": "answer text"
          }
        ]
        """;
    }

    private static List<GeneratedAnswerJson> ParseGeminiAnswers(string rawResponse)
    {
        var json = ExtractJsonArray(rawResponse);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        return JsonSerializer.Deserialize<List<GeneratedAnswerJson>>(json, options)
            ?? throw new InvalidOperationException("Gemini response JSON array was empty.");
    }

    private static string ExtractJsonArray(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Gemini returned empty response.");
        }

        var cleaned = text.Trim()
            .Replace("```json", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("```", string.Empty);

        var start = cleaned.IndexOf('[');
        var end = cleaned.LastIndexOf(']');

        if (start < 0 || end < 0 || end <= start)
        {
            throw new InvalidOperationException("Gemini response did not contain a JSON array.");
        }

        return cleaned.Substring(start, end - start + 1);
    }

    private static List<GeneratedDraftAnswerDto> MapAnswers(List<DraftQuestion> questions, List<GeneratedAnswerJson> parsedAnswers)
    {
        var answerMap = parsedAnswers
            .GroupBy(x => x.QuestionId)
            .ToDictionary(x => x.Key, x => x.First().Answer);

        return questions.Select(question => new GeneratedDraftAnswerDto
        {
            QuestionId = question.QuestionId,
            QuestionText = question.QuestionText,
            Answer = answerMap.TryGetValue(question.QuestionId, out var answer) && !string.IsNullOrWhiteSpace(answer)
                ? answer.Trim()
                : MissingInformationAnswer
        }).ToList();
    }

    private static List<GeneratedDraftAnswerDto> CreateFallbackAnswers(List<DraftQuestion> questions)
    {
        return questions.Select(question => new GeneratedDraftAnswerDto
        {
            QuestionId = question.QuestionId,
            QuestionText = question.QuestionText,
            Answer = MissingInformationAnswer
        }).ToList();
    }

    private static GenerateDraftAnswersResponseDto CreateSuccessResponse(List<GeneratedDraftAnswerDto> answers)
    {
        return new GenerateDraftAnswersResponseDto
        {
            Message = "AI draft answers generated successfully. Please review and save.",
            Answers = answers
        };
    }

    private static string ValueOrNotProvided(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Not provided" : value.Trim();
    }

    private sealed record DraftQuestion(int QuestionId, string QuestionText);

    private sealed class GeneratedAnswerJson
    {
        public int QuestionId { get; set; }
        public string? Answer { get; set; }
    }
}

