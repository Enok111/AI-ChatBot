using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Models;

namespace WhatsAppAIBusiness.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<BusinessKnowledgeQuestion> BusinessKnowledgeQuestions => Set<BusinessKnowledgeQuestion>();
    public DbSet<BusinessKnowledgeAnswer> BusinessKnowledgeAnswers => Set<BusinessKnowledgeAnswer>();
    public DbSet<AISetting> AISettings => Set<AISetting>();
    public DbSet<TestChatMessage> TestChatMessages => Set<TestChatMessage>();
    public DbSet<WhatsAppSetting> WhatsAppSettings => Set<WhatsAppSetting>();
    public DbSet<WhatsAppCustomer> WhatsAppCustomers => Set<WhatsAppCustomer>();
    public DbSet<WhatsAppConversation> WhatsAppConversations => Set<WhatsAppConversation>();
    public DbSet<WhatsAppMessage> WhatsAppMessages => Set<WhatsAppMessage>();
    public DbSet<TenantBookingHandoffSetting> TenantBookingHandoffSettings => Set<TenantBookingHandoffSetting>();
    public DbSet<BusinessTypeQuestionTemplate> BusinessTypeQuestionTemplates => Set<BusinessTypeQuestionTemplate>();
    public DbSet<ActionHandoff> ActionHandoffs => Set<ActionHandoff>();
    public DbSet<TenantMenuOption> TenantMenuOptions => Set<TenantMenuOption>();
    public DbSet<CustomerConversationState> CustomerConversationStates => Set<CustomerConversationState>();
    public DbSet<TenantBusinessProfile> TenantBusinessProfiles => Set<TenantBusinessProfile>();
    public DbSet<IndustryFlowTemplate> IndustryFlowTemplates => Set<IndustryFlowTemplate>();
    public DbSet<IndustryFlowStep> IndustryFlowSteps => Set<IndustryFlowStep>();
    public DbSet<TenantFlowCustomization> TenantFlowCustomizations => Set<TenantFlowCustomization>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(x => x.RoleId);
            entity.HasIndex(x => x.RoleName).IsUnique();
            entity.Property(x => x.RoleName).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.UserId);
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Role).WithMany(x => x.Users).HasForeignKey(x => x.RoleId);
        });

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(x => x.TenantId);
            entity.Property(x => x.BusinessName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.BusinessType).HasMaxLength(150);
            entity.Property(x => x.Industry).HasMaxLength(150);
            entity.Property(x => x.BusinessDescription).HasMaxLength(1000);
            entity.Property(x => x.SetupStatus).HasMaxLength(50).HasDefaultValue("Manual");
            entity.Property(x => x.ContactNumber).HasMaxLength(30);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.User).WithOne(x => x.Tenant).HasForeignKey<Tenant>(x => x.UserId);
        });

        modelBuilder.Entity<BusinessKnowledgeQuestion>(entity =>
        {
            entity.HasKey(x => x.QuestionId);
            entity.HasIndex(x => new { x.BusinessType, x.IsActive });
            entity.Property(x => x.Category).HasMaxLength(100).HasDefaultValue("General").IsRequired();
            entity.Property(x => x.QuestionText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.BusinessType).HasMaxLength(100).HasDefaultValue("Common").IsRequired();
            entity.Property(x => x.DisplayOrder).HasDefaultValue(0);
            entity.Property(x => x.SortOrder).HasDefaultValue(0);
            entity.Property(x => x.IsCommon).HasDefaultValue(true);
            entity.Property(x => x.IsRequired).HasDefaultValue(false);
        });

        modelBuilder.Entity<BusinessKnowledgeAnswer>(entity =>
        {
            entity.HasKey(x => x.AnswerId);
            entity.HasIndex(x => new { x.TenantId, x.QuestionId }).IsUnique();
            entity.Property(x => x.AnswerText).HasColumnType("nvarchar(max)");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.BusinessKnowledgeAnswers).HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Question).WithMany(x => x.Answers).HasForeignKey(x => x.QuestionId);
        });

        modelBuilder.Entity<AISetting>(entity =>
        {
            entity.HasKey(x => x.AISettingId);
            entity.Property(x => x.LanguageMode).HasMaxLength(50).HasDefaultValue("Tamil-English");
            entity.Property(x => x.ReplyTone).HasMaxLength(50).HasDefaultValue("Friendly");
            entity.Property(x => x.UseEmojis).HasDefaultValue(true);
            entity.Property(x => x.UnknownAnswerMessage).HasMaxLength(500);
            entity.HasOne(x => x.Tenant).WithOne(x => x.AISetting).HasForeignKey<AISetting>(x => x.TenantId);
        });

        modelBuilder.Entity<TestChatMessage>(entity =>
        {
            entity.HasKey(x => x.MessageId);
            entity.Property(x => x.SenderType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.MessageText).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.TestChatMessages).HasForeignKey(x => x.TenantId);
        });

        modelBuilder.Entity<WhatsAppSetting>(entity =>
        {
            entity.HasKey(x => x.WhatsAppSettingId);
            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.HasIndex(x => x.VerifyToken);
            entity.HasIndex(x => x.PhoneNumberId);
            entity.Property(x => x.PhoneNumberId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.WhatsAppBusinessAccountId).HasMaxLength(100);
            entity.Property(x => x.AccessToken).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.VerifyToken).HasMaxLength(200).IsRequired();
            entity.Property(x => x.WebhookUrl).HasMaxLength(500);
            entity.Property(x => x.IsConnected).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithOne(x => x.WhatsAppSetting).HasForeignKey<WhatsAppSetting>(x => x.TenantId);
        });

        modelBuilder.Entity<WhatsAppCustomer>(entity =>
        {
            entity.HasKey(x => x.WhatsAppCustomerId);
            entity.HasIndex(x => new { x.TenantId, x.PhoneNumber }).IsUnique();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ProfileName).HasMaxLength(150);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.WhatsAppCustomers).HasForeignKey(x => x.TenantId);
        });

        modelBuilder.Entity<WhatsAppConversation>(entity =>
        {
            entity.HasKey(x => x.WhatsAppConversationId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
            entity.Property(x => x.Status).HasMaxLength(30).HasDefaultValue("Open").IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.WhatsAppConversations).HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.WhatsAppCustomer).WithMany(x => x.Conversations).HasForeignKey(x => x.WhatsAppCustomerId);
        });


        modelBuilder.Entity<TenantBookingHandoffSetting>(entity =>
        {
            entity.HasKey(x => x.TenantBookingHandoffSettingsId);
            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.Property(x => x.ProviderName).HasMaxLength(100).HasDefaultValue("Business").IsRequired();
            entity.Property(x => x.ServiceName).HasMaxLength(150);
            entity.Property(x => x.BookingUrl).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.IsEnabled).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithOne(x => x.BookingHandoffSetting).HasForeignKey<TenantBookingHandoffSetting>(x => x.TenantId);
        });

        modelBuilder.Entity<BusinessTypeQuestionTemplate>(entity =>
        {
            entity.HasKey(x => x.BusinessTypeQuestionTemplateId);
            entity.HasIndex(x => x.BusinessType);
            entity.Property(x => x.BusinessType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.QuestionText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(100).IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.IsRequired).HasDefaultValue(false);
        });

        modelBuilder.Entity<ActionHandoff>(entity =>
        {
            entity.HasKey(x => x.ActionHandoffId);
            entity.HasIndex(x => new { x.TenantId, x.ActionType });
            entity.Property(x => x.ActionType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Label).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ServiceName).HasMaxLength(150);
            entity.Property(x => x.ActionUrl).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.TriggerKeywords).HasMaxLength(1000);
            entity.Property(x => x.IsEnabled).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.ActionHandoffs).HasForeignKey(x => x.TenantId);
        });
        modelBuilder.Entity<TenantMenuOption>(entity =>
        {
            entity.HasKey(x => x.MenuOptionId);
            entity.HasIndex(x => new { x.TenantId, x.OptionNumber }).IsUnique();
            entity.Property(x => x.OptionTitle).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Emoji).HasMaxLength(20);
            entity.Property(x => x.Keywords).HasMaxLength(500);
            entity.Property(x => x.ReplyMessage).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.ActionType).HasMaxLength(50);
            entity.Property(x => x.ActionUrl).HasMaxLength(500);
            entity.Property(x => x.IsEnabled).HasDefaultValue(true);
            entity.Property(x => x.DisplayOrder).HasDefaultValue(0);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.MenuOptions).HasForeignKey(x => x.TenantId);
        });
        modelBuilder.Entity<CustomerConversationState>(entity =>
        {
            entity.HasKey(x => x.StateId);
            entity.HasIndex(x => new { x.TenantId, x.CustomerPhone }).IsUnique();
            entity.Property(x => x.CustomerPhone).HasMaxLength(50).IsRequired();
            entity.Property(x => x.CurrentIntent).HasMaxLength(100);
            entity.Property(x => x.CurrentStep).HasMaxLength(100);
            entity.Property(x => x.CurrentFlowKey).HasMaxLength(100);
            entity.Property(x => x.LastMenuOptionTitle).HasMaxLength(100);
            entity.Property(x => x.LastUserMessage).HasColumnType("nvarchar(max)");
            entity.Property(x => x.LastBotReply).HasColumnType("nvarchar(max)");
            entity.Property(x => x.CollectedDataJson).HasColumnType("nvarchar(max)");
            entity.Property(x => x.IsCompleted).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.CustomerConversationStates).HasForeignKey(x => x.TenantId);
        });
        modelBuilder.Entity<IndustryFlowTemplate>(entity =>
        {
            entity.HasKey(x => x.TemplateId);
            entity.HasIndex(x => new { x.Industry, x.OptionNumber, x.FlowKey });
            entity.Property(x => x.Industry).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FlowKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FlowTitle).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
        });

        modelBuilder.Entity<IndustryFlowStep>(entity =>
        {
            entity.HasKey(x => x.StepId);
            entity.HasIndex(x => new { x.TemplateId, x.StepOrder });
            entity.Property(x => x.StepKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.BotQuestionTemplate).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.ExpectedInputType).HasMaxLength(100);
            entity.Property(x => x.SaveAsField).HasMaxLength(100);
            entity.Property(x => x.NextStepKey).HasMaxLength(100);
            entity.Property(x => x.IsCompletionStep).HasDefaultValue(false);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasOne(x => x.Template).WithMany(x => x.Steps).HasForeignKey(x => x.TemplateId);
        });

        modelBuilder.Entity<TenantFlowCustomization>(entity =>
        {
            entity.HasKey(x => x.CustomizationId);
            entity.HasIndex(x => new { x.TenantId, x.Industry, x.OptionNumber, x.FlowKey }).IsUnique();
            entity.Property(x => x.Industry).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FlowKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CustomBotQuestion).HasColumnType("nvarchar(max)");
            entity.Property(x => x.CustomFinalMessage).HasColumnType("nvarchar(max)");
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
        });
        modelBuilder.Entity<TenantBusinessProfile>(entity =>
        {
            entity.HasKey(x => x.BusinessProfileId);
            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.Property(x => x.LogoUrl).HasMaxLength(500);
            entity.Property(x => x.CoverImageUrl).HasMaxLength(500);
            entity.Property(x => x.BusinessDisplayName).HasMaxLength(150);
            entity.Property(x => x.Tagline).HasMaxLength(200);
            entity.Property(x => x.ShortDescription).HasMaxLength(500);
            entity.Property(x => x.FullDescription).HasColumnType("nvarchar(max)");
            entity.Property(x => x.Category).HasMaxLength(100);
            entity.Property(x => x.Location).HasMaxLength(300);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.ContactNumber).HasMaxLength(50);
            entity.Property(x => x.WhatsAppNumber).HasMaxLength(50);
            entity.Property(x => x.Email).HasMaxLength(150);
            entity.Property(x => x.OpeningHours).HasMaxLength(300);
            entity.Property(x => x.ProductsOrServices).HasColumnType("nvarchar(max)");
            entity.Property(x => x.DeliveryInfo).HasColumnType("nvarchar(max)");
            entity.Property(x => x.PaymentMethods).HasColumnType("nvarchar(max)");
            entity.Property(x => x.WarrantyInfo).HasColumnType("nvarchar(max)");
            entity.Property(x => x.ReturnPolicy).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RepairSupportInfo).HasColumnType("nvarchar(max)");
            entity.Property(x => x.FacebookUrl).HasMaxLength(500);
            entity.Property(x => x.InstagramUrl).HasMaxLength(500);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(500);
            entity.Property(x => x.GoogleMapUrl).HasMaxLength(500);
            entity.Property(x => x.StaffContactUrl).HasMaxLength(500);
            entity.Property(x => x.BrandTone).HasMaxLength(100);
            entity.Property(x => x.IsProfileCompleted).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithOne(x => x.BusinessProfile).HasForeignKey<TenantBusinessProfile>(x => x.TenantId);
        });
        modelBuilder.Entity<WhatsAppMessage>(entity =>
        {
            entity.HasKey(x => x.WhatsAppMessageId);
            entity.HasIndex(x => new { x.TenantId, x.CreatedAt });
            entity.Property(x => x.Direction).HasMaxLength(20).IsRequired();
            entity.Property(x => x.SenderType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.MessageText).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.MetaMessageId).HasMaxLength(200);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");
            entity.HasOne(x => x.Tenant).WithMany(x => x.WhatsAppMessages).HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.WhatsAppConversationId);
        });
    }
}













