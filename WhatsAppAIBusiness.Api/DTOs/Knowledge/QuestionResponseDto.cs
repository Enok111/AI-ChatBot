namespace WhatsAppAIBusiness.Api.DTOs.Knowledge;

public class QuestionResponseDto
{
    public int QuestionId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public int SortOrder { get; set; }
    public string BusinessType { get; set; } = "Common";
    public bool IsRequired { get; set; }
}

