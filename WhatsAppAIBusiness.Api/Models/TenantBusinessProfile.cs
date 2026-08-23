namespace WhatsAppAIBusiness.Api.Models;

public class TenantBusinessProfile
{
    public int BusinessProfileId { get; set; }
    public int TenantId { get; set; }
    public string? LogoUrl { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? BusinessDisplayName { get; set; }
    public string? Tagline { get; set; }
    public string? ShortDescription { get; set; }
    public string? FullDescription { get; set; }
    public string? Category { get; set; }
    public string? Location { get; set; }
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? Email { get; set; }
    public string? OpeningHours { get; set; }
    public string? ProductsOrServices { get; set; }
    public string? DeliveryInfo { get; set; }
    public string? PaymentMethods { get; set; }
    public string? WarrantyInfo { get; set; }
    public string? ReturnPolicy { get; set; }
    public string? RepairSupportInfo { get; set; }
    public string? FacebookUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? GoogleMapUrl { get; set; }
    public string? StaffContactUrl { get; set; }
    public string? BrandTone { get; set; }
    public bool IsProfileCompleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Tenant? Tenant { get; set; }
}
