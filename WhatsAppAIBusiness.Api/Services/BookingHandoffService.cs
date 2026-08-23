using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Booking;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class BookingHandoffService : IBookingHandoffService
{
    private const string DefaultProviderName = "Business";
    private const string DefaultServiceName = "Booking Support";
    private const string DefaultBookingUrl = "";
    private const string BookingStartMessage = "Sure! I can help with your booking request. Please share the date, time, and required details.";
    private const string GreetingMenu = "Hi 👋 How can I help you?\n\n1. Booking\n2. Prices\n3. Opening Hours\n4. Location\n5. Contact Staff\n\nPlease reply with a number or option name.";

    private static readonly string[] BookingDetailKeywords =
    {
        "today",
        "tomorrow",
        "monday",
        "tuesday",
        "wednesday",
        "thursday",
        "friday",
        "saturday",
        "sunday",
        "am",
        "pm",
        "kids",
        "kid"
    };

    private readonly AppDbContext _dbContext;

    public BookingHandoffService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BookingHandoffSettingsResponseDto> GetSettingsAsync(int tenantId)
    {
        var settings = await _dbContext.TenantBookingHandoffSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);

        return settings is null ? CreateDefaultResponse() : MapToResponse(settings);
    }

    public async Task<BookingHandoffSettingsResponseDto> SaveOrUpdateSettingsAsync(int tenantId, SaveBookingHandoffSettingsDto dto)
    {
        if (dto.IsEnabled && string.IsNullOrWhiteSpace(dto.BookingUrl))
        {
            throw new InvalidOperationException("Booking URL is required when booking handoff is enabled.");
        }

        var settings = await _dbContext.TenantBookingHandoffSettings
            .FirstOrDefaultAsync(x => x.TenantId == tenantId);

        if (settings is null)
        {
            settings = new TenantBookingHandoffSetting
            {
                TenantId = tenantId,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.TenantBookingHandoffSettings.Add(settings);
        }

        settings.IsEnabled = dto.IsEnabled;
        settings.ProviderName = NormalizeRequired(dto.ProviderName, DefaultProviderName);
        settings.ServiceName = NormalizeOptional(dto.ServiceName) ?? DefaultServiceName;
        settings.BookingUrl = NormalizeOptional(dto.BookingUrl) ?? string.Empty;
        settings.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        return MapToResponse(settings);
    }

    public async Task<string?> TryBuildReplyAsync(int tenantId, string customerMessage)
    {
        var settings = await _dbContext.TenantBookingHandoffSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IsEnabled);

        if (settings is null)
        {
            return null;
        }

        var bookingUrl = string.IsNullOrWhiteSpace(settings.BookingUrl)
            ? DefaultBookingUrl
            : settings.BookingUrl.Trim();

        var normalizedMessage = Normalize(customerMessage);

        if (IsGreetingOrMenuRequest(normalizedMessage))
        {
            return GreetingMenu;
        }

        if (IsPricesOption(normalizedMessage))
        {
            return $"Please check the latest prices and packages here:\n{bookingUrl}";
        }

        if (IsOpeningHoursOption(normalizedMessage))
        {
            return "Please check the latest opening hours on the booking page or contact staff directly.";
        }

        if (IsLocationOption(normalizedMessage))
        {
            return $"Please check the location details here:\n{bookingUrl}";
        }

        if (IsContactStaffOption(normalizedMessage))
        {
            return $"Please contact staff through this link for direct support:\n{bookingUrl}";
        }

        if (HasBookingDetails(normalizedMessage))
        {
            return $"Great! Please complete your booking using this link:\n{bookingUrl}";
        }

        if (IsBookOption(normalizedMessage))
        {
            return BookingStartMessage;
        }

        return null;
    }

    private static bool IsGreetingOrMenuRequest(string message)
    {
        return ContainsAnyWord(message, "hi", "hello", "hey", "start", "menu", "vanakkam");
    }

    private static bool IsBookOption(string message)
    {
        return message == "1"
            || ContainsAnyPhrase(message, "book", "book playzone", "book play zone", "booking", "playzone", "play zone");
    }

    private static bool IsPricesOption(string message)
    {
        return message == "2"
            || ContainsAnyWord(message, "price", "prices", "package", "packages");
    }

    private static bool IsOpeningHoursOption(string message)
    {
        return message == "3"
            || ContainsAnyPhrase(message, "opening hours", "open time", "closing time")
            || ContainsAnyWord(message, "time");
    }

    private static bool IsLocationOption(string message)
    {
        return message == "4"
            || ContainsAnyWord(message, "location", "address", "where");
    }

    private static bool IsContactStaffOption(string message)
    {
        return message == "5"
            || ContainsAnyWord(message, "contact", "staff", "phone", "call");
    }

    private static bool HasBookingDetails(string message)
    {
        if (Regex.IsMatch(message, @"^[1-5]$"))
        {
            return false;
        }

        return BookingDetailKeywords.Any(keyword => ContainsWord(message, keyword))
            || Regex.IsMatch(message, @"\b\d+\s*(kid|kids)\b")
            || Regex.IsMatch(message, @"\b\d{1,2}\s*(am|pm)\b")
            || Regex.IsMatch(message, @"\b\d{1,2}[:.]\d{2}\b");
    }

    private static bool ContainsAnyWord(string message, params string[] words)
    {
        return words.Any(word => ContainsWord(message, word));
    }

    private static bool ContainsAnyPhrase(string message, params string[] phrases)
    {
        return phrases.Any(phrase => message.Contains(phrase, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsWord(string message, string word)
    {
        return Regex.IsMatch(message, $@"(^|\W){Regex.Escape(word)}($|\W)", RegexOptions.IgnoreCase);
    }

    private static string Normalize(string value)
    {
        var lowered = value.Trim().ToLowerInvariant();
        return Regex.Replace(lowered, @"\s+", " ");
    }

    private static string NormalizeRequired(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static BookingHandoffSettingsResponseDto CreateDefaultResponse()
    {
        return new BookingHandoffSettingsResponseDto
        {
            IsEnabled = false,
            ProviderName = DefaultProviderName,
            ServiceName = DefaultServiceName,
            BookingUrl = string.Empty
        };
    }

    private static BookingHandoffSettingsResponseDto MapToResponse(TenantBookingHandoffSetting settings)
    {
        return new BookingHandoffSettingsResponseDto
        {
            IsEnabled = settings.IsEnabled,
            ProviderName = settings.ProviderName,
            ServiceName = settings.ServiceName,
            BookingUrl = settings.BookingUrl
        };
    }
}



