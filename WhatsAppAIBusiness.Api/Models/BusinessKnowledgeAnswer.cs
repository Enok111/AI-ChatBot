namespace WhatsAppAIBusiness.Api.Models;

public class BusinessKnowledgeAnswer
{
    public int AnswerId { get; set; }
    public int TenantId { get; set; }
    public int QuestionId { get; set; }
    public string? AnswerText { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Tenant? Tenant { get; set; }
    public BusinessKnowledgeQuestion? Question { get; set; }
}
