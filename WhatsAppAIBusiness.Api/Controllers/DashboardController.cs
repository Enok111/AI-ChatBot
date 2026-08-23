using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs;
using WhatsAppAIBusiness.Api.Helpers;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "TenantOnly")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;

    public DashboardController(AppDbContext dbContext, CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    [HttpGet("setup-status")]
    public async Task<IActionResult> GetSetupStatus()
    {
        var tenantId = _currentUser.TenantId;
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId);
        if (tenant is null)
        {
            return Unauthorized(new { message = "Tenant not found." });
        }

        var hasIncomingMessage = await _dbContext.WhatsAppMessages
            .AnyAsync(x => x.TenantId == tenantId && x.Direction == "Incoming");
        var hasOutgoingMessage = await _dbContext.WhatsAppMessages
            .AnyAsync(x => x.TenantId == tenantId && x.Direction == "Outgoing");

        var status = new DashboardSetupStatusDto
        {
            BusinessSetup = !string.IsNullOrWhiteSpace(tenant.BusinessName)
                && !string.IsNullOrWhiteSpace(tenant.BusinessType)
                && string.Equals(tenant.SetupStatus, "Completed", StringComparison.OrdinalIgnoreCase),
            BusinessProfile = await _dbContext.TenantBusinessProfiles
                .AnyAsync(x => x.TenantId == tenantId && x.IsProfileCompleted),
            AiTraining = await _dbContext.BusinessKnowledgeAnswers
                .AnyAsync(x => x.TenantId == tenantId && !string.IsNullOrWhiteSpace(x.AnswerText)),
            MenuOptions = await _dbContext.TenantMenuOptions
                .CountAsync(x => x.TenantId == tenantId && x.IsEnabled && !string.IsNullOrWhiteSpace(x.ReplyMessage)) >= 5,
            ActionHandoff = await _dbContext.ActionHandoffs
                .AnyAsync(x => x.TenantId == tenantId && x.IsEnabled),
            AiTestChat = await _dbContext.TestChatMessages
                .AnyAsync(x => x.TenantId == tenantId),
            WhatsAppSettings = await _dbContext.WhatsAppSettings
                .AnyAsync(x => x.TenantId == tenantId
                    && x.IsConnected
                    && !string.IsNullOrWhiteSpace(x.PhoneNumberId)
                    && !string.IsNullOrWhiteSpace(x.WhatsAppBusinessAccountId)
                    && !string.IsNullOrWhiteSpace(x.AccessToken)
                    && !string.IsNullOrWhiteSpace(x.VerifyToken)
                    && !string.IsNullOrWhiteSpace(x.WebhookUrl)),
            LiveWhatsAppTest = hasIncomingMessage && hasOutgoingMessage
        };

        return Ok(status);
    }
}


