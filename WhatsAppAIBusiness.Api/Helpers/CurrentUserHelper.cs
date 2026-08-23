using System.Security.Claims;

namespace WhatsAppAIBusiness.Api.Helpers;

public class CurrentUserHelper
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserHelper(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int UserId => int.Parse(GetRequiredClaim(ClaimTypes.NameIdentifier));

    public int TenantId => int.Parse(GetRequiredClaim("TenantId"));

    public string RoleName => GetRequiredClaim(ClaimTypes.Role);

    private string GetRequiredClaim(string claimType)
    {
        var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UnauthorizedAccessException($"Required claim '{claimType}' is missing.");
        }

        return value;
    }
}
