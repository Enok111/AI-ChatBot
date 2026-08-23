using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Knowledge;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class BusinessKnowledgeService : IBusinessKnowledgeService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<BusinessKnowledgeService> _logger;

    public BusinessKnowledgeService(AppDbContext dbContext, ILogger<BusinessKnowledgeService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<List<QuestionResponseDto>> GetActiveQuestionsAsync()
    {
        await EnsureMasterQuestionBankAsync();

        var questions = await _dbContext.BusinessKnowledgeQuestions
            .Where(x => x.IsActive && x.BusinessType == "Common")
            .OrderBy(x => x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder)
            .ToListAsync();

        return MapDistinctQuestions(questions);
    }

    public async Task<List<QuestionResponseDto>> GetActiveQuestionsAsync(int tenantId)
    {
        await EnsureMasterQuestionBankAsync();

        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);

        var businessType = NormalizeBusinessType(tenant?.BusinessType);

        var commonQuestions = await _dbContext.BusinessKnowledgeQuestions
            .Where(x => x.IsActive && x.BusinessType == "Common")
            .OrderBy(x => x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder)
            .ToListAsync();

        var businessTypeQuestions = string.Equals(businessType, "Common", StringComparison.OrdinalIgnoreCase)
            ? new List<BusinessKnowledgeQuestion>()
            : await _dbContext.BusinessKnowledgeQuestions
                .Where(x => x.IsActive && x.BusinessType == businessType)
                .OrderBy(x => x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder)
                .ToListAsync();

        var combinedQuestions = commonQuestions.Concat(businessTypeQuestions).ToList();
        var returnedQuestions = MapDistinctQuestions(combinedQuestions);
        var duplicateRemovedCount = combinedQuestions.Count - returnedQuestions.Count;

        _logger.LogInformation(
            "Business questions loaded. tenantId={TenantId} businessType={BusinessType} totalCommonQuestions={TotalCommonQuestions} totalBusinessTypeQuestions={TotalBusinessTypeQuestions} totalReturnedQuestions={TotalReturnedQuestions} duplicateQuestionsRemoved={DuplicateQuestionsRemoved}",
            tenantId,
            businessType,
            commonQuestions.Count,
            businessTypeQuestions.Count,
            returnedQuestions.Count,
            duplicateRemovedCount);

        return returnedQuestions;
    }

    public async Task SaveAnswersAsync(int tenantId, List<SaveAnswerDto> answers)
    {
        if (answers.Count == 0)
        {
            throw new InvalidOperationException("At least one answer is required.");
        }

        var questionIds = answers.Select(x => x.QuestionId).Distinct().ToList();
        var validQuestionIds = await _dbContext.BusinessKnowledgeQuestions
            .Where(x => questionIds.Contains(x.QuestionId) && x.IsActive)
            .Select(x => x.QuestionId)
            .ToListAsync();

        if (validQuestionIds.Count != questionIds.Count)
        {
            throw new InvalidOperationException("One or more question IDs are invalid.");
        }

        var existingAnswers = await _dbContext.BusinessKnowledgeAnswers
            .Where(x => x.TenantId == tenantId && questionIds.Contains(x.QuestionId))
            .ToListAsync();

        foreach (var answerDto in answers)
        {
            var answerText = string.IsNullOrWhiteSpace(answerDto.AnswerText) ? null : answerDto.AnswerText.Trim();
            var existing = existingAnswers.FirstOrDefault(x => x.QuestionId == answerDto.QuestionId);

            if (existing is null)
            {
                _dbContext.BusinessKnowledgeAnswers.Add(new BusinessKnowledgeAnswer
                {
                    TenantId = tenantId,
                    QuestionId = answerDto.QuestionId,
                    AnswerText = answerText,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.AnswerText = answerText;
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task<List<AnswerResponseDto>> GetAnswersAsync(int tenantId)
    {
        return await _dbContext.BusinessKnowledgeAnswers
            .Include(x => x.Question)
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Question!.SortOrder == 0 ? x.Question.DisplayOrder : x.Question.SortOrder)
            .Select(x => new AnswerResponseDto
            {
                AnswerId = x.AnswerId,
                QuestionId = x.QuestionId,
                Category = x.Question!.Category,
                QuestionText = x.Question.QuestionText,
                AnswerText = x.AnswerText,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();
    }

    public async Task<object> GetProgressAsync(int tenantId)
    {
        var activeQuestions = await GetActiveQuestionsAsync(tenantId);
        var activeQuestionIds = activeQuestions.Select(x => x.QuestionId).ToList();
        var totalQuestions = activeQuestionIds.Count;
        var answeredQuestions = await _dbContext.BusinessKnowledgeAnswers
            .CountAsync(x => x.TenantId == tenantId
                && activeQuestionIds.Contains(x.QuestionId)
                && !string.IsNullOrWhiteSpace(x.AnswerText));

        var completionPercentage = totalQuestions == 0
            ? 0
            : Math.Round(answeredQuestions * 100.0 / totalQuestions, 2);

        return new
        {
            totalQuestions,
            answeredQuestions,
            completionPercentage
        };
    }

    private async Task EnsureMasterQuestionBankAsync()
    {
        var questions = await _dbContext.BusinessKnowledgeQuestions.ToListAsync();
        var changed = false;

        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.BusinessType))
            {
                question.BusinessType = "Common";
                question.IsCommon = true;
                changed = true;
            }

            question.BusinessType = NormalizeBusinessType(question.BusinessType);
            question.IsCommon = question.BusinessType == "Common";

            if (string.IsNullOrWhiteSpace(question.Category))
            {
                question.Category = "General";
                changed = true;
            }

            if (question.SortOrder == 0 && question.DisplayOrder != 0)
            {
                question.SortOrder = question.DisplayOrder;
                changed = true;
            }
            else if (question.DisplayOrder == 0 && question.SortOrder != 0)
            {
                question.DisplayOrder = question.SortOrder;
                changed = true;
            }
        }

        var existingKeys = questions
            .Select(x => BuildQuestionKey(x.QuestionText, x.BusinessType))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var nextSortOrder = questions.Count == 0
            ? 0
            : questions.Max(x => x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder);

        foreach (var seed in GetSeedQuestions())
        {
            var key = BuildQuestionKey(seed.QuestionText, seed.BusinessType);
            if (existingKeys.Contains(key))
            {
                continue;
            }

            nextSortOrder = Math.Max(nextSortOrder + 10, seed.SortOrder);
            _dbContext.BusinessKnowledgeQuestions.Add(new BusinessKnowledgeQuestion
            {
                QuestionText = seed.QuestionText,
                BusinessType = seed.BusinessType,
                Category = seed.Category,
                SortOrder = seed.SortOrder,
                DisplayOrder = seed.SortOrder,
                IsRequired = seed.IsRequired,
                IsActive = true,
                IsCommon = seed.BusinessType == "Common"
            });
            existingKeys.Add(key);
            changed = true;
        }

        if (changed)
        {
            await _dbContext.SaveChangesAsync();
        }
    }

    private static List<QuestionResponseDto> MapDistinctQuestions(List<BusinessKnowledgeQuestion> questions)
    {
        return questions
            .GroupBy(x => NormalizeQuestion(x.QuestionText), StringComparer.OrdinalIgnoreCase)
            .Select(x => x
                .OrderBy(q => q.BusinessType == "Common" ? 0 : 1)
                .ThenBy(q => q.SortOrder == 0 ? q.DisplayOrder : q.SortOrder)
                .First())
            .OrderBy(x => x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder)
            .Select(x => new QuestionResponseDto
            {
                QuestionId = x.QuestionId,
                Category = string.IsNullOrWhiteSpace(x.Category) ? "General" : x.Category,
                QuestionText = x.QuestionText,
                DisplayOrder = x.DisplayOrder,
                SortOrder = x.SortOrder == 0 ? x.DisplayOrder : x.SortOrder,
                BusinessType = x.BusinessType,
                IsRequired = x.IsRequired
            })
            .ToList();
    }

    private static List<SeedQuestion> GetSeedQuestions()
    {
        return new List<SeedQuestion>
        {
            new("Common", "What is your business name?", "Business Basic Details", 10, true),
            new("Common", "What services do you offer?", "Business Basic Details", 20, true),
            new("Common", "What are your opening hours?", "Business Basic Details", 30, true),
            new("Common", "Where are you located?", "Business Basic Details", 40, true),
            new("Common", "What is your contact number?", "Business Basic Details", 50, true),
            new("Common", "What payment methods do you accept?", "Business Basic Details", 60, false),
            new("Common", "What should AI say if it does not know the answer?", "AI Support Rules", 70, true),
            new("Salon", "How can customers book an appointment?", "Salon", 110, true),
            new("Salon", "What salon services do you provide?", "Salon", 120, true),
            new("Salon", "What are your service prices?", "Salon", 130, false),
            new("Salon", "Do you accept walk-ins?", "Salon", 140, false),
            new("Salon", "What staff or stylist details should customers know?", "Salon", 150, false),
            new("Restaurant", "What food items or menu categories do you offer?", "Restaurant", 210, true),
            new("Restaurant", "Do you provide delivery?", "Restaurant", 220, false),
            new("Restaurant", "How can customers place an order?", "Restaurant", 230, true),
            new("Restaurant", "What are your popular items?", "Restaurant", 240, false),
            new("Restaurant", "Do you accept cash on delivery or online payment?", "Restaurant", 250, false),
            new("Playzone", "How can customers book a playzone slot?", "Playzone", 310, true),
            new("Playzone", "What age group is allowed?", "Playzone", 320, false),
            new("Playzone", "What is the price or package?", "Playzone", 330, false),
            new("Playzone", "How many kids can join per slot?", "Playzone", 340, false),
            new("Playzone", "What rules should parents know?", "Playzone", 350, false),
            new("Hotel", "What room types are available?", "Hotel", 410, true),
            new("Hotel", "How can customers reserve rooms?", "Hotel", 420, true),
            new("Hotel", "What are check-in and check-out times?", "Hotel", 430, false),
            new("Hotel", "What facilities are available?", "Hotel", 440, false),
            new("Hotel", "What payment or cancellation rules apply?", "Hotel", 450, false),
            new("Tuition", "What subjects do you teach?", "Tuition", 510, true),
            new("Tuition", "What grades or age groups do you support?", "Tuition", 520, false),
            new("Tuition", "What are the class schedules?", "Tuition", 530, false),
            new("Tuition", "What are the fees?", "Tuition", 540, false),
            new("Tuition", "How can students join?", "Tuition", 550, true)
        };
    }

    private static string BuildQuestionKey(string questionText, string businessType)
    {
        return $"{NormalizeBusinessType(businessType)}|{NormalizeQuestion(questionText)}";
    }

    private static string NormalizeQuestion(string value)
    {
        return string.Join(' ', value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string NormalizeBusinessType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Common";
        }

        var trimmed = value.Trim();
        var known = new[] { "Common", "Playzone", "Salon", "Restaurant", "Hotel", "Tuition", "Retail", "Healthcare", "Custom" };
        return known.FirstOrDefault(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase)) ?? trimmed;
    }

    private sealed record SeedQuestion(string BusinessType, string QuestionText, string Category, int SortOrder, bool IsRequired);
}
