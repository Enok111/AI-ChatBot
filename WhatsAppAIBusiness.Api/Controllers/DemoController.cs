using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/demo")]
[Authorize(Policy = "TenantOnly")]
public class DemoController : ControllerBase
{
    [HttpGet("retail-suggestions")]
    public IActionResult GetRetailSuggestions()
    {
        return Ok(new
        {
            warranty = "Most products come with brand or shop warranty depending on the item. Please ask staff to confirm warranty before purchase.",
            delivery = "Delivery is available within the local area. Delivery fee depends on customer location.",
            paymentMethods = "We accept cash, bank transfer, and card payments.",
            repairSupport = "We provide basic mobile repair support and can guide customers based on the issue.",
            stockAvailability = "Stock changes daily. Please tell us the product model and our staff will confirm availability."
        });
    }
}
