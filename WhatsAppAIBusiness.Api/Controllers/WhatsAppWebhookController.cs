using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/whatsapp/webhook")]
public class WhatsAppWebhookController : ControllerBase
{
    private const string ControllerVersion = "whatsapp-production-test-v2";
    private const string DefaultFallbackVerifyToken = "enok_verify_123";
    private readonly AppDbContext _dbContext;
    private readonly IWhatsAppMessageProcessorService _processor;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        AppDbContext dbContext,
        IWhatsAppMessageProcessorService processor,
        IConfiguration configuration,
        ILogger<WhatsAppWebhookController> logger)
    {
        _dbContext = dbContext;
        _processor = processor;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet("ping")]
    [AllowAnonymous]
    public IActionResult Ping()
    {
        Response.Headers["X-Webhook-Controller-Version"] = ControllerVersion;
        return Content("webhook-ping-ok", "text/plain");
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyWebhook(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        Response.Headers["X-Webhook-Controller-Version"] = ControllerVersion;

        var cleanMode = mode?.Trim();
        var cleanVerifyToken = verifyToken?.Trim();
        var cleanChallenge = challenge?.Trim();
        var fallbackVerifyToken = (_configuration["WhatsApp:VerifyToken"] ?? DefaultFallbackVerifyToken).Trim();

        var setting = string.IsNullOrWhiteSpace(cleanVerifyToken)
            ? null
            : await _dbContext.WhatsAppSettings.FirstOrDefaultAsync(x => x.VerifyToken.Trim() == cleanVerifyToken);

        var expectedToken = setting?.VerifyToken?.Trim();
        if (string.IsNullOrWhiteSpace(expectedToken))
        {
            expectedToken = fallbackVerifyToken;
        }

        var tokenMatches = !string.IsNullOrWhiteSpace(cleanVerifyToken)
            && !string.IsNullOrWhiteSpace(expectedToken)
            && string.Equals(cleanVerifyToken, expectedToken, StringComparison.Ordinal);

        _logger.LogInformation(
            "WhatsApp webhook verification request. mode={Mode} receivedVerifyTokenLength={ReceivedVerifyTokenLength} expectedVerifyTokenLength={ExpectedVerifyTokenLength} tokenMatches={TokenMatches} settingFound={SettingFound}",
            cleanMode,
            cleanVerifyToken?.Length ?? 0,
            expectedToken?.Length ?? 0,
            tokenMatches,
            setting is not null);

        if (string.Equals(cleanMode, "subscribe", StringComparison.Ordinal) && tokenMatches)
        {
            if (setting is not null)
            {
                setting.IsConnected = true;
                setting.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("WhatsApp webhook verified successfully with tenant setting. tenantId={TenantId} phoneNumberId={PhoneNumberId}", setting.TenantId, setting.PhoneNumberId);
            }
            else
            {
                _logger.LogInformation("WhatsApp webhook verified successfully with appsettings fallback token.");
            }

            return Content(cleanChallenge ?? string.Empty, "text/plain");
        }

        _logger.LogWarning(
            "WhatsApp webhook verification failed. mode={Mode} receivedVerifyTokenLength={ReceivedVerifyTokenLength} expectedVerifyTokenLength={ExpectedVerifyTokenLength} tokenMatches={TokenMatches} settingFound={SettingFound}",
            cleanMode,
            cleanVerifyToken?.Length ?? 0,
            expectedToken?.Length ?? 0,
            tokenMatches,
            setting is not null);

        return StatusCode(403);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> ReceiveWebhook([FromBody] JsonElement payload)
    {
        Response.Headers["X-Webhook-Controller-Version"] = ControllerVersion;

        if (payload.ValueKind is not JsonValueKind.Object)
        {
            _logger.LogWarning("WhatsApp webhook POST rejected because payload was not a JSON object.");
            return BadRequest(new { message = "Invalid WhatsApp webhook payload." });
        }

        try
        {
            _logger.LogInformation("WhatsApp webhook received");
            await _processor.ProcessIncomingWebhookAsync(payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error processing WhatsApp webhook. Returning 200 to Meta.");
        }

        return Ok();
    }
}
