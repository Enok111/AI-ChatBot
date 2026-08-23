namespace WhatsAppAIBusiness.Api.Models;

public class IndustryFlowStep
{
    public int StepId { get; set; }
    public int TemplateId { get; set; }
    public string StepKey { get; set; } = string.Empty;
    public int StepOrder { get; set; }
    public string BotQuestionTemplate { get; set; } = string.Empty;
    public string? ExpectedInputType { get; set; }
    public string? SaveAsField { get; set; }
    public string? NextStepKey { get; set; }
    public bool IsCompletionStep { get; set; }
    public bool IsActive { get; set; } = true;

    public IndustryFlowTemplate? Template { get; set; }
}
