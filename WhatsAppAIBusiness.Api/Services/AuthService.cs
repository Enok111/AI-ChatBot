using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.Auth;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly JwtHelper _jwtHelper;

    public AuthService(AppDbContext dbContext, JwtHelper jwtHelper)
    {
        _dbContext = dbContext;
        _jwtHelper = jwtHelper;
    }

    public async Task<LoginResponseDto> CreateSuperAdminAsync(CreateSuperAdminDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        if (await _dbContext.Users.AnyAsync(x => x.Email == normalizedEmail))
        {
            throw new InvalidOperationException("Email already exists.");
        }

        var role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.RoleName == "SuperAdmin")
            ?? throw new InvalidOperationException("SuperAdmin role is missing. Run the role seed script.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            RoleId = role.RoleId,
            IsActive = true
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
        user.Role = role;

        return BuildLoginResponse(user, role.RoleName, null);
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _dbContext.Users
            .Include(x => x.Role)
            .Include(x => x.Tenant)
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!user.IsActive || (user.Tenant is not null && !user.Tenant.IsActive))
        {
            throw new UnauthorizedAccessException("User account is inactive.");
        }

        var roleName = user.Role?.RoleName ?? throw new InvalidOperationException("User role is missing.");
        return BuildLoginResponse(user, roleName, user.Tenant?.TenantId);
    }

    private LoginResponseDto BuildLoginResponse(User user, string roleName, int? tenantId)
    {
        return new LoginResponseDto
        {
            Token = _jwtHelper.GenerateToken(user, roleName, tenantId),
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            RoleName = roleName,
            TenantId = tenantId
        };
    }
}