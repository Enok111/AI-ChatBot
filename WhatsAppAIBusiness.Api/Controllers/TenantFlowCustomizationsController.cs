using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.IndustryFlows;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Models;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/tenant-flow-customizations")]
[Authorize(Policy = "TenantOnly")]
public class TenantFlowCustomizationsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;
    private readonly ILogger<TenantFlowCustomizationsController> _logger;

    public TenantFlowCustomizationsController(AppDbContext dbContext, CurrentUserHelper currentUser, ILogger<TenantFlowCustomizationsController> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var tenantId = _currentUser.TenantId;
        var rows = await _dbContext.TenantFlowCustomizations.AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Industry)
            .ThenBy(x => x.OptionNumber)
            .Select(x => ToDto(x))
            .ToListAsync();

        return Ok(rows);
    }

    [HttpPut]
    public async Task<IActionResult> Save(List<TenantFlowCustomizationDto> request)
    {
        var tenantId = _currentUser.TenantId;
        foreach (var item in request.Where(x => !string.IsNullOrWhiteSpace(x.Industry) && !string.IsNullOrWhiteSpace(x.FlowKey) && x.OptionNumber is >= 1 and <= 5))
        {
            var industry = item.Industry.Trim();
            var flowKey = item.FlowKey.Trim();
            var existing = await _dbContext.TenantFlowCustomizations.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Industry == industry && x.OptionNumber == item.OptionNumber && x.FlowKey == flowKey);
            if (existing is null)
            {
                existing = new TenantFlowCustomization
                {
                    TenantId = tenantId,
                    Industry = industry,
                    OptionNumber = item.OptionNumber,
                    FlowKey = flowKey,
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.TenantFlowCustomizations.Add(existing);
            }

            existing.CustomBotQuestion = EmptyToNull(item.CustomBotQuestion);
            existing.CustomFinalMessage = EmptyToNull(item.CustomFinalMessage);
            existing.IsActive = item.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Tenant flow customizations saved. tenantId={TenantId} count={Count}", tenantId, request.Count);

        return Ok(await _dbContext.TenantFlowCustomizations.AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.Industry)
            .ThenBy(x => x.OptionNumber)
            .Select(x => ToDto(x))
            .ToListAsync());
    }

    [HttpPost("reset-default")]
    public async Task<IActionResult> ResetDefault()
    {
        var tenantId = _currentUser.TenantId;
        var rows = await _dbContext.TenantFlowCustomizations.Where(x => x.TenantId == tenantId).ToListAsync();
        _dbContext.TenantFlowCustomizations.RemoveRange(rows);
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Tenant flow customizations reset to defaults. tenantId={TenantId} removedCount={RemovedCount}", tenantId, rows.Count);
        return Ok(new { message = "Tenant flow customizations reset to default templates.", removedCount = rows.Count });
    }

    private static TenantFlowCustomizationDto ToDto(TenantFlowCustomization item) => new()
    {
        CustomizationId = item.CustomizationId,
        TenantId = item.TenantId,
        Industry = item.Industry,
        OptionNumber = item.OptionNumber,
        FlowKey = item.FlowKey,
        CustomBotQuestion = item.CustomBotQuestion,
        CustomFinalMessage = item.CustomFinalMessage,
        IsActive = item.IsActive
    };

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
