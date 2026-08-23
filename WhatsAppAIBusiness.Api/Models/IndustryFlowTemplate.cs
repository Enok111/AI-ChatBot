namespace WhatsAppAIBusiness.Api.Models;

public class IndustryFlowTemplate
{
    public int TemplateId { get; set; }
    public string Industry { get; set; } = string.Empty;
    public int OptionNumber { get; set; }
    public string FlowKey { get; set; } = string.Empty;
    public string FlowTitle { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<IndustryFlowStep> Steps { get; set; } = new List<IndustryFlowStep>();
}
