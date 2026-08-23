namespace WhatsAppAIBusiness.Api.DTOs;

public class DashboardSetupStatusDto
{
    public bool BusinessSetup { get; set; }
    public bool BusinessProfile { get; set; }
    public bool AiTraining { get; set; }
    public bool MenuOptions { get; set; }
    public bool ActionHandoff { get; set; }
    public bool AiTestChat { get; set; }
    public bool WhatsAppSettings { get; set; }
    public bool LiveWhatsAppTest { get; set; }
}


