using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppAIBusiness.Api.DTOs.Tenants;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SuperAdminOnly")]
public class TenantsController : ControllerBase
{
    private readonly ITenantService _tenantService;

    public TenantsController(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateTenant(CreateTenantDto dto)
    {
        try
        {
            return Ok(await _tenantService.CreateTenantAsync(dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetTenants()
    {
        return Ok(await _tenantService.GetTenantsAsync());
    }

    [HttpGet("{tenantId:int}")]
    public async Task<IActionResult> GetTenant(int tenantId)
    {
        var tenant = await _tenantService.GetTenantAsync(tenantId);
        return tenant is null ? NotFound(new { message = "Tenant not found." }) : Ok(tenant);
    }

    [HttpPut("{tenantId:int}/status")]
    public async Task<IActionResult> UpdateTenantStatus(int tenantId, UpdateTenantStatusDto dto)
    {
        var tenant = await _tenantService.UpdateTenantStatusAsync(tenantId, dto.IsActive);
        return tenant is null ? NotFound(new { message = "Tenant not found." }) : Ok(tenant);
    }
}
