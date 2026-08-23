using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.ActionHandoffs;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class ActionHandoffService : IActionHandoffService
{
    private readonly AppDbContext _dbContext;

    public ActionHandoffService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ActionHandoffResponseDto>> GetSettingsAsync(int tenantId)
    {
        var handoffs = await _dbContext.ActionHandoffs
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.IsEnabled)
            .ThenBy(x => x.ActionType)
            .ToListAsync();

        return handoffs.Select(MapToResponse).ToList();
    }

    public async Task<ActionHandoffResponseDto> SaveOrUpdateAsync(int tenantId, SaveActionHandoffDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Label))
        {
            throw new InvalidOperationException("Action label is required.");
        }

        if (dto.IsEnabled && string.IsNullOrWhiteSpace(dto.ActionUrl))
        {
            throw new InvalidOperationException("Action URL is required when the handoff is enabled.");
        }

        ActionHandoff? handoff = null;
        if (dto.ActionHandoffId.HasValue && dto.ActionHandoffId.Value > 0)
        {
            handoff = await _dbContext.ActionHandoffs
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.ActionHandoffId == dto.ActionHandoffId.Value);
        }

        handoff ??= await _dbContext.ActionHandoffs
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.ActionType == NormalizeRequired(dto.ActionType, "Booking"));

        if (handoff is null)
        {
            handoff = new ActionHandoff
            {
                TenantId = tenantId,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.ActionHandoffs.Add(handoff);
        }

        handoff.ActionType = NormalizeRequired(dto.ActionType, "Booking");
        handoff.Label = NormalizeRequired(dto.Label, handoff.ActionType);
        handoff.ServiceName = NormalizeOptional(dto.ServiceName) ?? handoff.Label;
        handoff.ActionUrl = NormalizeOptional(dto.ActionUrl) ?? string.Empty;
        handoff.TriggerKeywords = NormalizeOptional(dto.TriggerKeywords);
        handoff.IsEnabled = dto.IsEnabled;
        handoff.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        return MapToResponse(handoff);
    }

    private static ActionHandoffResponseDto MapToResponse(ActionHandoff handoff)
    {
        return new ActionHandoffResponseDto
        {
            ActionHandoffId = handoff.ActionHandoffId,
            ActionType = handoff.ActionType,
            Label = handoff.Label,
            ServiceName = handoff.ServiceName,
            ActionUrl = handoff.ActionUrl,
            TriggerKeywords = handoff.TriggerKeywords,
            IsEnabled = handoff.IsEnabled,
            CreatedAt = handoff.CreatedAt,
            UpdatedAt = handoff.UpdatedAt
        };
    }

    private static string NormalizeRequired(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
