using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.BusinessProfile;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Models;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/business-profile")]
[Authorize(Policy = "TenantOnly")]
public class BusinessProfileController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;
    private readonly ILogger<BusinessProfileController> _logger;

    public BusinessProfileController(AppDbContext dbContext, CurrentUserHelper currentUser, ILogger<BusinessProfileController> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var tenant = await LoadTenantAsync();
        if (tenant is null)
        {
            return Unauthorized(new { message = "Tenant not found." });
        }

        var profile = await _dbContext.TenantBusinessProfiles.FirstOrDefaultAsync(x => x.TenantId == tenant.TenantId);
        if (profile is null)
        {
            profile = CreateDefaultProfile(tenant);
            profile.IsProfileCompleted = IsCompleted(profile);
            _dbContext.TenantBusinessProfiles.Add(profile);
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Business profile created. tenantId={TenantId} isProfileCompleted={IsProfileCompleted}", tenant.TenantId, profile.IsProfileCompleted);
        }
        else
        {
            _logger.LogInformation("Business profile loaded. tenantId={TenantId} isProfileCompleted={IsProfileCompleted}", tenant.TenantId, profile.IsProfileCompleted);
        }

        return Ok(ToDto(profile));
    }

    [HttpPut]
    public async Task<IActionResult> Save(BusinessProfileDto request)
    {
        var tenant = await LoadTenantAsync();
        if (tenant is null)
        {
            return Unauthorized(new { message = "Tenant not found." });
        }

        var profile = await _dbContext.TenantBusinessProfiles.FirstOrDefaultAsync(x => x.TenantId == tenant.TenantId);
        if (profile is null)
        {
            profile = CreateDefaultProfile(tenant);
            _dbContext.TenantBusinessProfiles.Add(profile);
        }

        Apply(profile, request);
        profile.TenantId = tenant.TenantId;
        profile.IsProfileCompleted = IsCompleted(profile);
        profile.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Business profile updated. tenantId={TenantId} isProfileCompleted={IsProfileCompleted}", tenant.TenantId, profile.IsProfileCompleted);

        return Ok(ToDto(profile));
    }

    [HttpPost("reset-demo")]
    public async Task<IActionResult> ResetDemo()
    {
        var tenant = await LoadTenantAsync();
        if (tenant is null)
        {
            return Unauthorized(new { message = "Tenant not found." });
        }

        var profile = await _dbContext.TenantBusinessProfiles.FirstOrDefaultAsync(x => x.TenantId == tenant.TenantId);
        if (profile is null)
        {
            profile = new TenantBusinessProfile { TenantId = tenant.TenantId, CreatedAt = DateTime.UtcNow };
            _dbContext.TenantBusinessProfiles.Add(profile);
        }

        var defaultProfile = CreateDefaultProfile(tenant);
        Apply(profile, ToDto(defaultProfile));
        if (IsRetailBusinessType(tenant.BusinessType))
        {
            ApplyRetailDemo(profile);
        }

        profile.TenantId = tenant.TenantId;
        profile.IsProfileCompleted = IsCompleted(profile);
        profile.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Business profile reset-demo applied. tenantId={TenantId} isProfileCompleted={IsProfileCompleted}", tenant.TenantId, profile.IsProfileCompleted);

        return Ok(ToDto(profile));
    }

    private Task<Tenant?> LoadTenantAsync()
    {
        var tenantId = _currentUser.TenantId;
        return _dbContext.Tenants.FirstOrDefaultAsync(x => x.TenantId == tenantId);
    }

    private static TenantBusinessProfile CreateDefaultProfile(Tenant tenant)
    {
        var profile = new TenantBusinessProfile
        {
            TenantId = tenant.TenantId,
            BusinessDisplayName = EmptyToNull(tenant.BusinessName),
            Category = EmptyToNull(tenant.BusinessType) ?? EmptyToNull(tenant.Industry),
            ShortDescription = EmptyToNull(tenant.BusinessDescription),
            FullDescription = EmptyToNull(tenant.BusinessDescription),
            Location = EmptyToNull(tenant.Address),
            Address = EmptyToNull(tenant.Address),
            ContactNumber = EmptyToNull(tenant.ContactNumber),
            WhatsAppNumber = EmptyToNull(tenant.ContactNumber),
            ProductsOrServices = EmptyToNull(tenant.BusinessDescription),
            BrandTone = "Friendly",
            CreatedAt = DateTime.UtcNow
        };

        if (IsRetailBusinessType(tenant.BusinessType))
        {
            ApplyRetailDemo(profile);
        }

        return profile;
    }

    private static void ApplyRetailDemo(TenantBusinessProfile profile)
    {
        profile.BusinessDisplayName = "ABC Retail Shop";
        profile.Tagline = "Your trusted mobile and accessories store";
        profile.ShortDescription = "We sell mobile phones, accessories, and provide basic mobile repair support.";
        profile.FullDescription = "ABC Retail Shop helps customers find mobile phones, chargers, earphones, phone covers, tempered glass, power banks, memory cards, SIM cards, and basic repair support.";
        profile.Category = "Retail / Mobile & Accessories Store";
        profile.Location = "Jaffna, Sri Lanka";
        profile.OpeningHours = "Monday to Saturday, 9:00 AM to 6:00 PM. Sunday closed.";
        profile.ProductsOrServices = "Mobile phones, chargers, earphones, headphones, phone covers, tempered glass, power banks, memory cards, SIM cards, and basic mobile repair support.";
        profile.DeliveryInfo = "Delivery is available within the local area. Delivery fee depends on customer location. Store pickup is also available.";
        profile.PaymentMethods = "Cash, bank transfer, and card payments are accepted.";
        profile.WarrantyInfo = "Most products come with brand or shop warranty depending on the item. Please ask staff to confirm warranty before purchase.";
        profile.ReturnPolicy = "Returns or exchanges depend on product condition, warranty terms, and shop policy. Please contact staff for confirmation.";
        profile.RepairSupportInfo = "Basic mobile repair support is available. Customers can explain the issue and staff will guide them.";
        profile.BrandTone = "Friendly";
    }

    private static void Apply(TenantBusinessProfile profile, BusinessProfileDto request)
    {
        profile.LogoUrl = EmptyToNull(request.LogoUrl);
        profile.CoverImageUrl = EmptyToNull(request.CoverImageUrl);
        profile.BusinessDisplayName = EmptyToNull(request.BusinessDisplayName);
        profile.Tagline = EmptyToNull(request.Tagline);
        profile.ShortDescription = EmptyToNull(request.ShortDescription);
        profile.FullDescription = EmptyToNull(request.FullDescription);
        profile.Category = EmptyToNull(request.Category);
        profile.Location = EmptyToNull(request.Location);
        profile.Address = EmptyToNull(request.Address);
        profile.ContactNumber = EmptyToNull(request.ContactNumber);
        profile.WhatsAppNumber = EmptyToNull(request.WhatsAppNumber);
        profile.Email = EmptyToNull(request.Email);
        profile.OpeningHours = EmptyToNull(request.OpeningHours);
        profile.ProductsOrServices = EmptyToNull(request.ProductsOrServices);
        profile.DeliveryInfo = EmptyToNull(request.DeliveryInfo);
        profile.PaymentMethods = EmptyToNull(request.PaymentMethods);
        profile.WarrantyInfo = EmptyToNull(request.WarrantyInfo);
        profile.ReturnPolicy = EmptyToNull(request.ReturnPolicy);
        profile.RepairSupportInfo = EmptyToNull(request.RepairSupportInfo);
        profile.FacebookUrl = EmptyToNull(request.FacebookUrl);
        profile.InstagramUrl = EmptyToNull(request.InstagramUrl);
        profile.WebsiteUrl = EmptyToNull(request.WebsiteUrl);
        profile.GoogleMapUrl = EmptyToNull(request.GoogleMapUrl);
        profile.StaffContactUrl = EmptyToNull(request.StaffContactUrl);
        profile.BrandTone = EmptyToNull(request.BrandTone);
    }

    private static BusinessProfileDto ToDto(TenantBusinessProfile profile) => new()
    {
        BusinessProfileId = profile.BusinessProfileId,
        TenantId = profile.TenantId,
        LogoUrl = profile.LogoUrl,
        CoverImageUrl = profile.CoverImageUrl,
        BusinessDisplayName = profile.BusinessDisplayName,
        Tagline = profile.Tagline,
        ShortDescription = profile.ShortDescription,
        FullDescription = profile.FullDescription,
        Category = profile.Category,
        Location = profile.Location,
        Address = profile.Address,
        ContactNumber = profile.ContactNumber,
        WhatsAppNumber = profile.WhatsAppNumber,
        Email = profile.Email,
        OpeningHours = profile.OpeningHours,
        ProductsOrServices = profile.ProductsOrServices,
        DeliveryInfo = profile.DeliveryInfo,
        PaymentMethods = profile.PaymentMethods,
        WarrantyInfo = profile.WarrantyInfo,
        ReturnPolicy = profile.ReturnPolicy,
        RepairSupportInfo = profile.RepairSupportInfo,
        FacebookUrl = profile.FacebookUrl,
        InstagramUrl = profile.InstagramUrl,
        WebsiteUrl = profile.WebsiteUrl,
        GoogleMapUrl = profile.GoogleMapUrl,
        StaffContactUrl = profile.StaffContactUrl,
        BrandTone = profile.BrandTone,
        IsProfileCompleted = profile.IsProfileCompleted
    };

    private static bool IsCompleted(TenantBusinessProfile profile)
    {
        return !string.IsNullOrWhiteSpace(profile.BusinessDisplayName)
            && !string.IsNullOrWhiteSpace(profile.Category)
            && !string.IsNullOrWhiteSpace(profile.ShortDescription)
            && (!string.IsNullOrWhiteSpace(profile.Location) || !string.IsNullOrWhiteSpace(profile.Address))
            && (!string.IsNullOrWhiteSpace(profile.ContactNumber) || !string.IsNullOrWhiteSpace(profile.WhatsAppNumber))
            && !string.IsNullOrWhiteSpace(profile.OpeningHours)
            && !string.IsNullOrWhiteSpace(profile.ProductsOrServices);
    }

    private static bool IsRetailBusinessType(string? value)
    {
        var normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
        return normalized.Contains("retail")
            || normalized.Contains("mobile")
            || normalized.Contains("shop")
            || normalized.Contains("store")
            || normalized.Contains("accessories");
    }

    private static string? EmptyToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

