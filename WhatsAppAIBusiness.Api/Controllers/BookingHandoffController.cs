using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppAIBusiness.Api.DTOs.Booking;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/booking-handoff")]
[Authorize(Policy = "TenantOnly")]
public class BookingHandoffController : ControllerBase
{
    private readonly IBookingHandoffService _bookingHandoffService;
    private readonly CurrentUserHelper _currentUser;

    public BookingHandoffController(IBookingHandoffService bookingHandoffService, CurrentUserHelper currentUser)
    {
        _bookingHandoffService = bookingHandoffService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetSettings()
    {
        return Ok(await _bookingHandoffService.GetSettingsAsync(_currentUser.TenantId));
    }

    [HttpPost]
    public async Task<IActionResult> SaveSettings(SaveBookingHandoffSettingsDto dto)
    {
        try
        {
            var settings = await _bookingHandoffService.SaveOrUpdateSettingsAsync(_currentUser.TenantId, dto);
            return Ok(settings);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
