namespace WhatsAppAIBusiness.Api.Models;

public class BusinessTypeQuestionTemplate
{
    public int BusinessTypeQuestionTemplateId { get; set; }
    public string BusinessType { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; } = true;
}
