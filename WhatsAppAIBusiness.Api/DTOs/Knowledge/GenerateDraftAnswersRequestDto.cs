namespace WhatsAppAIBusiness.Api.DTOs.Knowledge;

public class GenerateDraftAnswersRequestDto
{
    public string? BusinessName { get; set; }
    public string? BusinessType { get; set; }
    public string? Location { get; set; }
    public string? ContactNumber { get; set; }
    public string? OpeningHours { get; set; }
    public string? MainProductsOrServices { get; set; }
    public string? DeliveryInfo { get; set; }
    public string? PaymentMethods { get; set; }
    public string? ExtraNotes { get; set; }
    public bool OverwriteExisting { get; set; }
}
