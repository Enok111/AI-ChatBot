using System.ComponentModel.DataAnnotations;

namespace WhatsAppAIBusiness.Api.DTOs.Tenants;

public class CreateTenantDto
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string BusinessName { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? BusinessType { get; set; }

    [MaxLength(150)]
    public string? Industry { get; set; }

    [MaxLength(1000)]
    public string? BusinessDescription { get; set; }

    [MaxLength(30)]
    public string? ContactNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }
}

