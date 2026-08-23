using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Knowledge;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/tenant-answers")]
[Authorize(Policy = "TenantOnly")]
public class TenantAnswersController : ControllerBase
{
    private readonly ITenantAnswerDraftService _draftService;
    private readonly AppDbContext _dbContext;    private readonly ILogger<TenantAnswersController> _logger;

    public TenantAnswersController(
        ITenantAnswerDraftService draftService,
        AppDbContext dbContext,        ILogger<TenantAnswersController> logger)
    {
        _draftService = draftService;
        _dbContext = dbContext;        _logger = logger;
    }

    [HttpPost("generate-draft")]
    public async Task<IActionResult> GenerateDraftAnswers(GenerateDraftAnswersRequestDto request)
    {
        var tenantId = await TryGetTenantIdAsync();
        if (!tenantId.HasValue)
        {
            return Unauthorized(new { message = "Tenant ID not found in token. Please login again." });
        }

        try
        {
            var response = await _draftService.GenerateDraftAnswersAsync(tenantId.Value, request);
            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message == "No business questions found.")
        {
            return NotFound(new { message = "No business questions found." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI answer generation failed for TenantId: {TenantId}", tenantId.Value);
            return StatusCode(500, new { message = "AI answer generation failed. Please try again." });
        }
    }

    private async Task<int?> TryGetTenantIdAsync()
    {
        var tenantClaimTypes = new[]
        {
            "tenantId",
            "TenantId",
            "tenant_id"
        };

        foreach (var claimType in tenantClaimTypes)
        {
            var claimValue = User.FindFirstValue(claimType);
            if (int.TryParse(claimValue, out var tenantId) && tenantId > 0)
            {
                return tenantId;
            }
        }

        var nameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(nameIdentifier, out var userId) || userId <= 0)
        {
            return null;
        }

        return await _dbContext.Tenants
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.TenantId)
            .FirstOrDefaultAsync();
    }
}




