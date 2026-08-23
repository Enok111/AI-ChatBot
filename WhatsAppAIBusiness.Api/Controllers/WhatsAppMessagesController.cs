using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.WhatsApp;
using WhatsAppAIBusiness.Api.Helpers;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/whatsapp/messages")]
[Authorize(Policy = "TenantOnly")]
public class WhatsAppMessagesController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;
    private readonly ILogger<WhatsAppMessagesController> _logger;

    public WhatsAppMessagesController(
        AppDbContext dbContext,
        CurrentUserHelper currentUser,
        ILogger<WhatsAppMessagesController> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages([FromQuery] int take = 100)
    {
        var tenantId = _currentUser.TenantId;
        var safeTake = Math.Clamp(take, 1, 500);

        var messages = await _dbContext.WhatsAppMessages
            .AsNoTracking()
            .Include(x => x.Conversation!)
                .ThenInclude(x => x.WhatsAppCustomer)
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(safeTake)
            .ToListAsync();

        var response = messages.Select(x => new WhatsAppMessageLogDto
        {
            MessageId = x.WhatsAppMessageId,
            TenantId = x.TenantId,
            CustomerPhone = x.Conversation?.WhatsAppCustomer?.PhoneNumber ?? string.Empty,
            Direction = x.Direction,
            SenderType = x.SenderType,
            MessageText = x.MessageText,
            MetaMessageId = x.MetaMessageId,
            Status = ResolveStatus(x.Direction, x.MetaMessageId),
            CreatedAt = x.CreatedAt
        }).ToList();

        _logger.LogInformation(
            "WhatsApp message logs read. tenantId={TenantId} source={Source} messageRoute={MessageRoute} actionHandoffMatched={ActionHandoffMatched} messageStatus={MessageStatus} count={Count}",
            tenantId,
            "API",
            "WHATSAPP_MESSAGES",
            false,
            "Read",
            response.Count);

        return Ok(response);
    }

    private static string ResolveStatus(string direction, string? metaMessageId)
    {
        if (direction.Equals("Incoming", StringComparison.OrdinalIgnoreCase))
        {
            return "Received";
        }

        return !string.IsNullOrWhiteSpace(metaMessageId) ? "Sent" : "Failed/Pending";
    }
}
