using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.IndustryFlows;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/industry-flows")]
[Authorize(Policy = "TenantOnly")]
public class IndustryFlowsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;

    public IndustryFlowsController(AppDbContext dbContext, CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetForCurrentTenant()
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == _currentUser.TenantId);
        if (tenant is null)
        {
            return Unauthorized(new { message = "Tenant not found." });
        }

        var industry = IndustryFlowDefaults.GetBusinessCategory(tenant.BusinessType ?? tenant.Industry);
        var dbTemplates = await LoadDbTemplatesAsync(industry);
        var templates = dbTemplates.Count > 0
            ? dbTemplates
            : IndustryFlowDefaults.All.Where(x => x.Industry.Equals(industry, StringComparison.OrdinalIgnoreCase)).Select(ToDto).ToList();

        return Ok(new { industry, templates });
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetAll()
    {
        var dbTemplates = await _dbContext.IndustryFlowTemplates.AsNoTracking()
            .Include(x => x.Steps.Where(s => s.IsActive))
            .Where(x => x.IsActive)
            .OrderBy(x => x.Industry)
            .ThenBy(x => x.OptionNumber)
            .ToListAsync();

        var templates = dbTemplates.Count > 0
            ? dbTemplates.Select(ToDto).ToList()
            : IndustryFlowDefaults.All.Select(ToDto).ToList();

        return Ok(templates.GroupBy(x => x.Industry).Select(group => new
        {
            industry = group.Key,
            templates = group.OrderBy(x => x.OptionNumber).ToList()
        }));
    }

    private async Task<List<IndustryFlowTemplateDto>> LoadDbTemplatesAsync(string industry)
    {
        return await _dbContext.IndustryFlowTemplates.AsNoTracking()
            .Include(x => x.Steps.Where(s => s.IsActive))
            .Where(x => x.IsActive && x.Industry == industry)
            .OrderBy(x => x.OptionNumber)
            .Select(x => ToDto(x))
            .ToListAsync();
    }

    private static IndustryFlowTemplateDto ToDto(IndustryFlowTemplate template) => new()
    {
        TemplateId = template.TemplateId,
        Industry = template.Industry,
        OptionNumber = template.OptionNumber,
        FlowKey = template.FlowKey,
        FlowTitle = template.FlowTitle,
        Description = template.Description,
        IsActive = template.IsActive,
        Steps = template.Steps.OrderBy(s => s.StepOrder).Select(s => new IndustryFlowStepDto
        {
            StepId = s.StepId,
            TemplateId = s.TemplateId,
            StepKey = s.StepKey,
            StepOrder = s.StepOrder,
            BotQuestionTemplate = s.BotQuestionTemplate,
            ExpectedInputType = s.ExpectedInputType,
            SaveAsField = s.SaveAsField,
            NextStepKey = s.NextStepKey,
            IsCompletionStep = s.IsCompletionStep,
            IsActive = s.IsActive
        }).ToList()
    };

    private static IndustryFlowTemplateDto ToDto(IndustryFlowTemplateDefinition template) => new()
    {
        TemplateId = 0,
        Industry = template.Industry,
        OptionNumber = template.OptionNumber,
        FlowKey = template.FlowKey,
        FlowTitle = template.FlowTitle,
        Description = template.Description,
        IsActive = true,
        Steps = template.Steps.OrderBy(s => s.StepOrder).Select(s => new IndustryFlowStepDto
        {
            StepId = 0,
            TemplateId = 0,
            StepKey = s.StepKey,
            StepOrder = s.StepOrder,
            BotQuestionTemplate = s.BotQuestionTemplate,
            ExpectedInputType = s.ExpectedInputType,
            SaveAsField = s.SaveAsField,
            NextStepKey = s.NextStepKey,
            IsCompletionStep = s.IsCompletionStep,
            IsActive = true
        }).ToList()
    };
}
