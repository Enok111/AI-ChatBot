using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppAIBusiness.Api.DTOs.MenuOptions;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/menu-options")]
[Authorize(Policy = "TenantOnly")]
public class MenuOptionsController : ControllerBase
{
    private readonly IMenuOptionService _menuOptionService;
    private readonly CurrentUserHelper _currentUser;

    public MenuOptionsController(IMenuOptionService menuOptionService, CurrentUserHelper currentUser)
    {
        _menuOptionService = menuOptionService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        return Ok(await _menuOptionService.GetOrCreateAsync(_currentUser.TenantId));
    }

    [HttpPut]
    public async Task<IActionResult> Save(List<MenuOptionDto> options)
    {
        try
        {
            return Ok(await _menuOptionService.SaveAsync(_currentUser.TenantId, options));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("reset-default")]
    public async Task<IActionResult> ResetDefault()
    {
        try
        {
            return Ok(await _menuOptionService.ResetDefaultsAsync(_currentUser.TenantId));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
