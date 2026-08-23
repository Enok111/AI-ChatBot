using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Tenants;
using WhatsAppAIBusiness.Api.Helpers;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/tenant")]
[Authorize(Policy = "TenantOnly")]
public class TenantBusinessSetupController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;

    public TenantBusinessSetupController(AppDbContext dbContext, CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    [HttpGet("business-setup")]
    public async Task<IActionResult> GetBusinessSetup()
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == _currentUser.TenantId);
        return tenant is null ? NotFound(new { message = "Tenant not found." }) : Ok(MapResponse(tenant));
    }

    [HttpPut("business-setup")]
    public async Task<IActionResult> UpdateBusinessSetup(UpdateTenantBusinessSetupDto dto)
    {
        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(x => x.TenantId == _currentUser.TenantId);
        if (tenant is null)
        {
            return NotFound(new { message = "Tenant not found." });
        }

        tenant.BusinessType = NormalizeOptional(dto.BusinessType) ?? tenant.BusinessType;
        tenant.Industry = NormalizeOptional(dto.Industry);
        tenant.BusinessDescription = NormalizeOptional(dto.BusinessDescription);
        tenant.SetupStatus = string.IsNullOrWhiteSpace(tenant.BusinessType) ? "Manual" : "Completed";

        await _dbContext.SaveChangesAsync();

        return Ok(MapResponse(tenant));
    }

    private static TenantBusinessSetupResponseDto MapResponse(WhatsAppAIBusiness.Api.Models.Tenant tenant)
    {
        return new TenantBusinessSetupResponseDto
        {
            TenantId = tenant.TenantId,
            BusinessName = tenant.BusinessName,
            BusinessType = tenant.BusinessType,
            Industry = tenant.Industry,
            BusinessDescription = tenant.BusinessDescription,
            SetupStatus = string.IsNullOrWhiteSpace(tenant.SetupStatus) ? "Manual" : tenant.SetupStatus
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

