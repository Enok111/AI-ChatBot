namespace WhatsAppAIBusiness.Api.DTOs.IndustryFlows;

public class IndustryFlowTemplateDto
{
    public int TemplateId { get; set; }
    public string Industry { get; set; } = string.Empty;
    public int OptionNumber { get; set; }
    public string FlowKey { get; set; } = string.Empty;
    public string FlowTitle { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public List<IndustryFlowStepDto> Steps { get; set; } = new();
}
