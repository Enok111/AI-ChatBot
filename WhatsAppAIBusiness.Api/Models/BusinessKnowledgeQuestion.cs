namespace WhatsAppAIBusiness.Api.Models;

public class BusinessKnowledgeQuestion
{
    public int QuestionId { get; set; }
    public string Category { get; set; } = "General";
    public string QuestionText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string BusinessType { get; set; } = "Common";
    public bool IsCommon { get; set; } = true;
    public bool IsRequired { get; set; }

    public ICollection<BusinessKnowledgeAnswer> Answers { get; set; } = new List<BusinessKnowledgeAnswer>();
}
