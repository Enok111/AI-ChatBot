using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Tenants;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class TenantService : ITenantService
{
    private readonly AppDbContext _dbContext;

    public TenantService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TenantResponseDto> CreateTenantAsync(CreateTenantDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        if (await _dbContext.Users.AnyAsync(x => x.Email == normalizedEmail))
        {
            throw new InvalidOperationException("Email already exists.");
        }

        var tenantRole = await _dbContext.Roles.FirstOrDefaultAsync(x => x.RoleName == "Tenant")
            ?? throw new InvalidOperationException("Tenant role is missing. Run the role seed script.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            RoleId = tenantRole.RoleId,
            IsActive = true
        };

        var tenant = new Tenant
        {
            User = user,
            BusinessName = dto.BusinessName.Trim(),
            BusinessType = NormalizeOptional(dto.BusinessType),
            Industry = NormalizeOptional(dto.Industry),
            BusinessDescription = NormalizeOptional(dto.BusinessDescription),
            SetupStatus = string.IsNullOrWhiteSpace(dto.BusinessType) ? "Manual" : "Completed",
            ContactNumber = dto.ContactNumber,
            Address = dto.Address,
            IsActive = true,
            AISetting = new AISetting
            {
                WelcomeMessage = $"Welcome to {dto.BusinessName.Trim()}. How can I help you today?"
            }
        };

        _dbContext.Tenants.Add(tenant);
        await _dbContext.SaveChangesAsync();

        return MapTenant(tenant);
    }

    public async Task<List<TenantResponseDto>> GetTenantsAsync()
    {
        var tenants = await _dbContext.Tenants
            .Include(x => x.User)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return tenants.Select(MapTenant).ToList();
    }

    public async Task<TenantResponseDto?> GetTenantAsync(int tenantId)
    {
        var tenant = await _dbContext.Tenants.Include(x => x.User).FirstOrDefaultAsync(x => x.TenantId == tenantId);
        return tenant is null ? null : MapTenant(tenant);
    }

    public async Task<TenantResponseDto?> UpdateTenantStatusAsync(int tenantId, bool isActive)
    {
        var tenant = await _dbContext.Tenants.Include(x => x.User).FirstOrDefaultAsync(x => x.TenantId == tenantId);
        if (tenant is null)
        {
            return null;
        }

        tenant.IsActive = isActive;
        if (tenant.User is not null)
        {
            tenant.User.IsActive = isActive;
        }

        await _dbContext.SaveChangesAsync();
        return MapTenant(tenant);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static TenantResponseDto MapTenant(Tenant tenant)
    {
        return new TenantResponseDto
        {
            TenantId = tenant.TenantId,
            UserId = tenant.UserId,
            FullName = tenant.User?.FullName ?? string.Empty,
            Email = tenant.User?.Email ?? string.Empty,
            BusinessName = tenant.BusinessName,
            BusinessType = tenant.BusinessType,
            Industry = tenant.Industry,
            BusinessDescription = tenant.BusinessDescription,
            SetupStatus = tenant.SetupStatus,
            ContactNumber = tenant.ContactNumber,
            Address = tenant.Address,
            IsActive = tenant.IsActive,
            CreatedAt = tenant.CreatedAt
        };
    }
}
