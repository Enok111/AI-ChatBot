using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Chat;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/test-chat")]
[Authorize(Policy = "TenantOnly")]
public class TestChatController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IAIBusinessReplyService _aiBusinessReplyService;
    private readonly CurrentUserHelper _currentUser;

    public TestChatController(
        AppDbContext dbContext,
        IAIBusinessReplyService aiBusinessReplyService,
        CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _aiBusinessReplyService = aiBusinessReplyService;
        _currentUser = currentUser;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask(TestChatRequestDto dto)
    {
        var tenantId = _currentUser.TenantId;

        try
        {
            var customerMessage = dto.Message.Trim();

            _dbContext.TestChatMessages.Add(new TestChatMessage
            {
                TenantId = tenantId,
                SenderType = "Customer",
                MessageText = customerMessage
            });

            var aiReply = await _aiBusinessReplyService.GenerateTenantReplyAsync(tenantId, customerMessage, "AI_TEST_CHAT", $"AI_TEST_CHAT_{tenantId}");

            var aiMessage = new TestChatMessage
            {
                TenantId = tenantId,
                SenderType = "AI",
                MessageText = aiReply
            };

            _dbContext.TestChatMessages.Add(aiMessage);
            await _dbContext.SaveChangesAsync();

            return Ok(new TestChatResponseDto
            {
                Response = aiReply,
                CreatedAt = aiMessage.CreatedAt
            });
        }
        catch (Exception)
        {
            return BadRequest(new { message = "AI Test Chat failed. Please try again." });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> History()
    {
        var tenantId = _currentUser.TenantId;
        var history = await _dbContext.TestChatMessages
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.MessageId,
                x.SenderType,
                x.MessageText,
                x.CreatedAt
            })
            .ToListAsync();

        return Ok(history);
    }
}





