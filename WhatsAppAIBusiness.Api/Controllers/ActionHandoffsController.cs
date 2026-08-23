using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppAIBusiness.Api.DTOs.ActionHandoffs;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/action-handoffs")]
[Authorize(Policy = "TenantOnly")]
public class ActionHandoffsController : ControllerBase
{
    private readonly IActionHandoffService _actionHandoffService;
    private readonly CurrentUserHelper _currentUser;

    public ActionHandoffsController(IActionHandoffService actionHandoffService, CurrentUserHelper currentUser)
    {
        _actionHandoffService = actionHandoffService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetSettings()
    {
        return Ok(await _actionHandoffService.GetSettingsAsync(_currentUser.TenantId));
    }

    [HttpPost]
    public async Task<IActionResult> SaveSettings(SaveActionHandoffDto dto)
    {
        try
        {
            return Ok(await _actionHandoffService.SaveOrUpdateAsync(_currentUser.TenantId, dto));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
