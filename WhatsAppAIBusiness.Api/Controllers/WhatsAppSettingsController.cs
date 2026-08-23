using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.WhatsApp;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/whatsapp-settings")]
[Route("api/whatsapp/settings")]
[Authorize(Roles = "Tenant")]
public class WhatsAppSettingsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IWhatsAppSettingsService _settingsService;
    private readonly IWhatsAppCloudService _whatsAppCloudService;
    private readonly CurrentUserHelper _currentUser;

    public WhatsAppSettingsController(
        AppDbContext dbContext,
        IWhatsAppSettingsService settingsService,
        IWhatsAppCloudService whatsAppCloudService,
        CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _settingsService = settingsService;
        _whatsAppCloudService = whatsAppCloudService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetSettings()
    {
        var settings = await _settingsService.GetSettingsAsync(_currentUser.TenantId);
        return Ok(settings);
    }

    [HttpPost]
    public async Task<IActionResult> SaveSettings(SaveWhatsAppSettingsDto dto)
    {
        try
        {
            var settings = await _settingsService.SaveOrUpdateSettingsAsync(_currentUser.TenantId, dto);
            return Ok(settings);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("send-test-message")]
    public async Task<IActionResult> SendTestMessage(SendTestWhatsAppMessageDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ToPhoneNumber))
        {
            return BadRequest(new { message = "To phone number is required." });
        }

        if (string.IsNullOrWhiteSpace(dto.Message))
        {
            return BadRequest(new { message = "Message is required." });
        }

        var settings = await _dbContext.WhatsAppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == _currentUser.TenantId);

        if (settings is null)
        {
            return BadRequest(new { message = "WhatsApp settings are missing. Save settings before sending a test message." });
        }

        var result = await _whatsAppCloudService.SendTextMessageAsync(
            settings.PhoneNumberId,
            settings.AccessToken,
            dto.ToPhoneNumber.Trim(),
            dto.Message.Trim());

        return Ok(result);
    }

    [HttpGet("messages")]
    public async Task<IActionResult> GetRecentMessages()
    {
        var tenantId = _currentUser.TenantId;
        var messages = await _dbContext.WhatsAppMessages
            .AsNoTracking()
            .Include(x => x.Conversation!)
                .ThenInclude(x => x.WhatsAppCustomer)
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new WhatsAppMessageResponseDto
            {
                CustomerPhoneNumber = x.Conversation!.WhatsAppCustomer!.PhoneNumber,
                ProfileName = x.Conversation.WhatsAppCustomer.ProfileName,
                Direction = x.Direction,
                SenderType = x.SenderType,
                MessageText = x.MessageText,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return Ok(messages);
    }
}
