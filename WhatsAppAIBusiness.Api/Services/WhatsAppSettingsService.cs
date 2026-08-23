using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.WhatsApp;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class WhatsAppSettingsService : IWhatsAppSettingsService
{
    private readonly AppDbContext _dbContext;

    public WhatsAppSettingsService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WhatsAppSettingsResponseDto> GetSettingsAsync(int tenantId)
    {
        var settings = await _dbContext.WhatsAppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);

        return settings is null ? CreateDefaultResponse() : MapToResponse(settings);
    }

    public async Task<WhatsAppSettingsResponseDto> SaveOrUpdateSettingsAsync(int tenantId, SaveWhatsAppSettingsDto dto)
    {
        var settings = await _dbContext.WhatsAppSettings
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);

        var phoneNumberId = dto.PhoneNumberId?.Trim() ?? string.Empty;
        var verifyToken = dto.VerifyToken?.Trim() ?? string.Empty;

        if (settings is null)
        {
            Validate(dto, requireAccessToken: true);

            settings = new WhatsAppSetting
            {
                TenantId = tenantId,
                PhoneNumberId = phoneNumberId,
                WhatsAppBusinessAccountId = NormalizeOptional(dto.WhatsAppBusinessAccountId),
                AccessToken = dto.AccessToken?.Trim() ?? string.Empty,
                VerifyToken = verifyToken,
                WebhookUrl = NormalizeOptional(dto.WebhookUrl),
                IsConnected = dto.IsConnected ?? false,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.WhatsAppSettings.Add(settings);
        }
        else
        {
            Validate(dto, requireAccessToken: false);

            var connectionFieldsChanged = !string.Equals(settings.PhoneNumberId, phoneNumberId, StringComparison.Ordinal)
                || !string.Equals(settings.VerifyToken, verifyToken, StringComparison.Ordinal);

            settings.PhoneNumberId = phoneNumberId;
            settings.WhatsAppBusinessAccountId = NormalizeOptional(dto.WhatsAppBusinessAccountId);
            if (!string.IsNullOrWhiteSpace(dto.AccessToken))
            {
                settings.AccessToken = dto.AccessToken.Trim();
            }
            settings.VerifyToken = verifyToken;
            settings.WebhookUrl = NormalizeOptional(dto.WebhookUrl);
            settings.IsConnected = dto.IsConnected ?? (connectionFieldsChanged ? false : settings.IsConnected);
            settings.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();

        return MapToResponse(settings);
    }

    private static void Validate(SaveWhatsAppSettingsDto dto, bool requireAccessToken)
    {
        if (string.IsNullOrWhiteSpace(dto.PhoneNumberId))
        {
            throw new InvalidOperationException("Phone Number ID is required.");
        }

        if (requireAccessToken && string.IsNullOrWhiteSpace(dto.AccessToken))
        {
            throw new InvalidOperationException("Access token is required.");
        }

        if (string.IsNullOrWhiteSpace(dto.VerifyToken))
        {
            throw new InvalidOperationException("Verify token is required.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static WhatsAppSettingsResponseDto CreateDefaultResponse()
    {
        return new WhatsAppSettingsResponseDto
        {
            PhoneNumberId = string.Empty,
            WhatsAppBusinessAccountId = string.Empty,
            AccessToken = string.Empty,
            VerifyToken = string.Empty,
            WebhookUrl = string.Empty,
            IsConnected = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    private static WhatsAppSettingsResponseDto MapToResponse(WhatsAppSetting settings)
    {
        return new WhatsAppSettingsResponseDto
        {
            PhoneNumberId = settings.PhoneNumberId,
            WhatsAppBusinessAccountId = settings.WhatsAppBusinessAccountId,
            AccessToken = string.Empty,
            VerifyToken = settings.VerifyToken,
            WebhookUrl = settings.WebhookUrl,
            IsConnected = settings.IsConnected,
            CreatedAt = settings.CreatedAt,
            UpdatedAt = settings.UpdatedAt
        };
    }
}

