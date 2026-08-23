/*
    12_GenericMultiBusinessPlatform.sql
    Safe migration for generic multi-business WhatsApp AI platform support.
    - Does not drop tables.
    - Does not delete data.
    - Keeps existing BusinessKnowledgeQuestions and BusinessKnowledgeAnswers.
    - Converts BusinessKnowledgeQuestions into a reusable master question bank.
*/

IF COL_LENGTH('dbo.Tenants', 'BusinessType') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD BusinessType NVARCHAR(150) NULL;
END

IF COL_LENGTH('dbo.Tenants', 'Industry') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD Industry NVARCHAR(150) NULL;
END

IF COL_LENGTH('dbo.Tenants', 'BusinessDescription') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD BusinessDescription NVARCHAR(1000) NULL;
END

IF COL_LENGTH('dbo.Tenants', 'SetupStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD SetupStatus NVARCHAR(50) NULL CONSTRAINT DF_Tenants_SetupStatus DEFAULT 'Manual';
END
GO

UPDATE dbo.Tenants
SET SetupStatus = 'Manual'
WHERE SetupStatus IS NULL;
GO

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'BusinessType') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions ADD BusinessType NVARCHAR(100) NULL;
END

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'SortOrder') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions ADD SortOrder INT NOT NULL CONSTRAINT DF_BusinessKnowledgeQuestions_SortOrder DEFAULT 0;
END

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'IsCommon') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions ADD IsCommon BIT NOT NULL CONSTRAINT DF_BusinessKnowledgeQuestions_IsCommon DEFAULT 1;
END

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'IsRequired') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions ADD IsRequired BIT NOT NULL CONSTRAINT DF_BusinessKnowledgeQuestions_IsRequired DEFAULT 0;
END
GO

UPDATE dbo.BusinessKnowledgeQuestions
SET BusinessType = 'Common'
WHERE BusinessType IS NULL OR LTRIM(RTRIM(BusinessType)) = '';

UPDATE dbo.BusinessKnowledgeQuestions
SET Category = 'General'
WHERE Category IS NULL OR LTRIM(RTRIM(Category)) = '';

UPDATE dbo.BusinessKnowledgeQuestions
SET SortOrder = DisplayOrder
WHERE SortOrder = 0 AND DisplayOrder IS NOT NULL AND DisplayOrder <> 0;

UPDATE dbo.BusinessKnowledgeQuestions
SET DisplayOrder = SortOrder
WHERE (DisplayOrder IS NULL OR DisplayOrder = 0) AND SortOrder <> 0;

UPDATE dbo.BusinessKnowledgeQuestions
SET IsCommon = CASE WHEN BusinessType = 'Common' THEN 1 ELSE 0 END;
GO

IF OBJECT_ID('dbo.BusinessTypeQuestionTemplates', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BusinessTypeQuestionTemplates
    (
        BusinessTypeQuestionTemplateId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        BusinessType NVARCHAR(100) NOT NULL,
        QuestionText NVARCHAR(500) NOT NULL,
        Category NVARCHAR(100) NOT NULL,
        SortOrder INT NOT NULL,
        IsRequired BIT NOT NULL CONSTRAINT DF_BusinessTypeQuestionTemplates_IsRequired DEFAULT 0,
        IsActive BIT NOT NULL CONSTRAINT DF_BusinessTypeQuestionTemplates_IsActive DEFAULT 1
    );

    CREATE INDEX IX_BusinessTypeQuestionTemplates_BusinessType
        ON dbo.BusinessTypeQuestionTemplates(BusinessType);
END
GO

IF OBJECT_ID('dbo.ActionHandoffs', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ActionHandoffs
    (
        ActionHandoffId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        ActionType NVARCHAR(50) NOT NULL,
        Label NVARCHAR(150) NOT NULL,
        ServiceName NVARCHAR(150) NULL,
        ActionUrl NVARCHAR(1000) NOT NULL,
        TriggerKeywords NVARCHAR(1000) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_ActionHandoffs_IsEnabled DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ActionHandoffs_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT FK_ActionHandoffs_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE INDEX IX_ActionHandoffs_TenantId_ActionType
        ON dbo.ActionHandoffs(TenantId, ActionType);
END
GO

DECLARE @Questions TABLE
(
    BusinessType NVARCHAR(100),
    QuestionText NVARCHAR(500),
    Category NVARCHAR(100),
    SortOrder INT,
    IsRequired BIT
);

INSERT INTO @Questions (BusinessType, QuestionText, Category, SortOrder, IsRequired)
VALUES
('Common', 'What is your business name?', 'Business Basic Details', 10, 1),
('Common', 'What services do you offer?', 'Business Basic Details', 20, 1),
('Common', 'What are your opening hours?', 'Business Basic Details', 30, 1),
('Common', 'Where are you located?', 'Business Basic Details', 40, 1),
('Common', 'What is your contact number?', 'Business Basic Details', 50, 1),
('Common', 'What payment methods do you accept?', 'Business Basic Details', 60, 0),
('Common', 'What should AI say if it does not know the answer?', 'AI Support Rules', 70, 1),
('Salon', 'How can customers book an appointment?', 'Salon', 110, 1),
('Salon', 'What salon services do you provide?', 'Salon', 120, 1),
('Salon', 'What are your service prices?', 'Salon', 130, 0),
('Salon', 'Do you accept walk-ins?', 'Salon', 140, 0),
('Salon', 'What staff or stylist details should customers know?', 'Salon', 150, 0),
('Restaurant', 'What food items or menu categories do you offer?', 'Restaurant', 210, 1),
('Restaurant', 'Do you provide delivery?', 'Restaurant', 220, 0),
('Restaurant', 'How can customers place an order?', 'Restaurant', 230, 1),
('Restaurant', 'What are your popular items?', 'Restaurant', 240, 0),
('Restaurant', 'Do you accept cash on delivery or online payment?', 'Restaurant', 250, 0),
('Playzone', 'How can customers book a playzone slot?', 'Playzone', 310, 1),
('Playzone', 'What age group is allowed?', 'Playzone', 320, 0),
('Playzone', 'What is the price or package?', 'Playzone', 330, 0),
('Playzone', 'How many kids can join per slot?', 'Playzone', 340, 0),
('Playzone', 'What rules should parents know?', 'Playzone', 350, 0),
('Hotel', 'What room types are available?', 'Hotel', 410, 1),
('Hotel', 'How can customers reserve rooms?', 'Hotel', 420, 1),
('Hotel', 'What are check-in and check-out times?', 'Hotel', 430, 0),
('Hotel', 'What facilities are available?', 'Hotel', 440, 0),
('Hotel', 'What payment or cancellation rules apply?', 'Hotel', 450, 0),
('Tuition', 'What subjects do you teach?', 'Tuition', 510, 1),
('Tuition', 'What grades or age groups do you support?', 'Tuition', 520, 0),
('Tuition', 'What are the class schedules?', 'Tuition', 530, 0),
('Tuition', 'What are the fees?', 'Tuition', 540, 0),
('Tuition', 'How can students join?', 'Tuition', 550, 1);

INSERT INTO dbo.BusinessKnowledgeQuestions
(
    Category,
    QuestionText,
    DisplayOrder,
    SortOrder,
    IsActive,
    BusinessType,
    IsCommon,
    IsRequired
)
SELECT
    q.Category,
    q.QuestionText,
    q.SortOrder,
    q.SortOrder,
    1,
    q.BusinessType,
    CASE WHEN q.BusinessType = 'Common' THEN 1 ELSE 0 END,
    q.IsRequired
FROM @Questions q
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.BusinessKnowledgeQuestions existing
    WHERE LOWER(LTRIM(RTRIM(existing.QuestionText))) = LOWER(LTRIM(RTRIM(q.QuestionText)))
      AND COALESCE(NULLIF(LTRIM(RTRIM(existing.BusinessType)), ''), 'Common') = q.BusinessType
);

INSERT INTO dbo.BusinessTypeQuestionTemplates (BusinessType, QuestionText, Category, SortOrder, IsRequired, IsActive)
SELECT q.BusinessType, q.QuestionText, q.Category, q.SortOrder, q.IsRequired, 1
FROM @Questions q
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.BusinessTypeQuestionTemplates existing
    WHERE existing.BusinessType = q.BusinessType
      AND existing.QuestionText = q.QuestionText
);
GO

IF OBJECT_ID('dbo.TenantBookingHandoffSettings', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.ActionHandoffs
    (
        TenantId,
        ActionType,
        Label,
        ServiceName,
        ActionUrl,
        TriggerKeywords,
        IsEnabled,
        CreatedAt,
        UpdatedAt
    )
    SELECT
        b.TenantId,
        'Booking',
        'Booking Support',
        COALESCE(NULLIF(b.ServiceName, ''), 'Booking Support'),
        b.BookingUrl,
        'book,booking,reserve,slot,appointment,schedule',
        b.IsEnabled,
        GETDATE(),
        GETDATE()
    FROM dbo.TenantBookingHandoffSettings b
    WHERE b.IsEnabled = 1
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.ActionHandoffs a
          WHERE a.TenantId = b.TenantId
            AND a.ActionType = 'Booking'
      );
END
GO

IF OBJECT_ID('dbo.TenantMenuOptions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantMenuOptions
    (
        MenuOptionId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        OptionNumber INT NOT NULL,
        OptionTitle NVARCHAR(100) NOT NULL,
        Emoji NVARCHAR(20) NULL,
        Keywords NVARCHAR(500) NULL,
        ReplyMessage NVARCHAR(MAX) NOT NULL,
        ActionType NVARCHAR(50) NULL,
        ActionUrl NVARCHAR(500) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_TenantMenuOptions_IsEnabled DEFAULT 1,
        DisplayOrder INT NOT NULL CONSTRAINT DF_TenantMenuOptions_DisplayOrder DEFAULT 0,
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_TenantMenuOptions_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_TenantMenuOptions_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE UNIQUE INDEX UX_TenantMenuOptions_TenantId_OptionNumber
        ON dbo.TenantMenuOptions(TenantId, OptionNumber);
END
GO

IF OBJECT_ID('dbo.CustomerConversationStates', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerConversationStates
    (
        StateId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        CustomerPhone NVARCHAR(50) NOT NULL,
        CurrentIntent NVARCHAR(100) NULL,
        LastMenuOptionNumber INT NULL,
        LastMenuOptionTitle NVARCHAR(100) NULL,
        LastUserMessage NVARCHAR(MAX) NULL,
        LastBotReply NVARCHAR(MAX) NULL,
        ExpiresAt DATETIME NOT NULL,
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_CustomerConversationStates_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_CustomerConversationStates_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE UNIQUE INDEX UX_CustomerConversationStates_TenantId_CustomerPhone
        ON dbo.CustomerConversationStates(TenantId, CustomerPhone);
END
GO

IF OBJECT_ID('dbo.CustomerConversationStates', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.CustomerConversationStates', 'CurrentOptionNumber') IS NULL
        ALTER TABLE dbo.CustomerConversationStates ADD CurrentOptionNumber INT NULL;

    IF COL_LENGTH('dbo.CustomerConversationStates', 'CurrentStep') IS NULL
        ALTER TABLE dbo.CustomerConversationStates ADD CurrentStep NVARCHAR(100) NULL;

    IF COL_LENGTH('dbo.CustomerConversationStates', 'CollectedDataJson') IS NULL
        ALTER TABLE dbo.CustomerConversationStates ADD CollectedDataJson NVARCHAR(MAX) NULL;

    IF COL_LENGTH('dbo.CustomerConversationStates', 'IsCompleted') IS NULL
        ALTER TABLE dbo.CustomerConversationStates ADD IsCompleted BIT NOT NULL CONSTRAINT DF_CustomerConversationStates_IsCompleted DEFAULT 0;
END
GO
IF OBJECT_ID('dbo.TenantBusinessProfiles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantBusinessProfiles
    (
        BusinessProfileId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        LogoUrl NVARCHAR(500) NULL,
        CoverImageUrl NVARCHAR(500) NULL,
        BusinessDisplayName NVARCHAR(150) NULL,
        Tagline NVARCHAR(200) NULL,
        ShortDescription NVARCHAR(500) NULL,
        FullDescription NVARCHAR(MAX) NULL,
        Category NVARCHAR(100) NULL,
        Location NVARCHAR(300) NULL,
        Address NVARCHAR(500) NULL,
        ContactNumber NVARCHAR(50) NULL,
        WhatsAppNumber NVARCHAR(50) NULL,
        Email NVARCHAR(150) NULL,
        OpeningHours NVARCHAR(300) NULL,
        ProductsOrServices NVARCHAR(MAX) NULL,
        DeliveryInfo NVARCHAR(MAX) NULL,
        PaymentMethods NVARCHAR(MAX) NULL,
        WarrantyInfo NVARCHAR(MAX) NULL,
        ReturnPolicy NVARCHAR(MAX) NULL,
        RepairSupportInfo NVARCHAR(MAX) NULL,
        FacebookUrl NVARCHAR(500) NULL,
        InstagramUrl NVARCHAR(500) NULL,
        WebsiteUrl NVARCHAR(500) NULL,
        GoogleMapUrl NVARCHAR(500) NULL,
        StaffContactUrl NVARCHAR(500) NULL,
        BrandTone NVARCHAR(100) NULL,
        IsProfileCompleted BIT NOT NULL CONSTRAINT DF_TenantBusinessProfiles_IsProfileCompleted DEFAULT 0,
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_TenantBusinessProfiles_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_TenantBusinessProfiles_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE UNIQUE INDEX UX_TenantBusinessProfiles_TenantId
        ON dbo.TenantBusinessProfiles(TenantId);
END
GO

IF OBJECT_ID('dbo.TenantBusinessProfiles', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'LogoUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD LogoUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'CoverImageUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD CoverImageUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'BusinessDisplayName') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD BusinessDisplayName NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'Tagline') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD Tagline NVARCHAR(200) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'ShortDescription') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD ShortDescription NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'FullDescription') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD FullDescription NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'Category') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD Category NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'Location') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD Location NVARCHAR(300) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'Address') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD Address NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'ContactNumber') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD ContactNumber NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'WhatsAppNumber') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD WhatsAppNumber NVARCHAR(50) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'Email') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD Email NVARCHAR(150) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'OpeningHours') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD OpeningHours NVARCHAR(300) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'ProductsOrServices') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD ProductsOrServices NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'DeliveryInfo') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD DeliveryInfo NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'PaymentMethods') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD PaymentMethods NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'WarrantyInfo') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD WarrantyInfo NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'ReturnPolicy') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD ReturnPolicy NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'RepairSupportInfo') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD RepairSupportInfo NVARCHAR(MAX) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'FacebookUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD FacebookUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'InstagramUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD InstagramUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'WebsiteUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD WebsiteUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'GoogleMapUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD GoogleMapUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'StaffContactUrl') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD StaffContactUrl NVARCHAR(500) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'BrandTone') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD BrandTone NVARCHAR(100) NULL;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'IsProfileCompleted') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD IsProfileCompleted BIT NOT NULL CONSTRAINT DF_TenantBusinessProfiles_IsProfileCompleted DEFAULT 0 WITH VALUES;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'CreatedAt') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD CreatedAt DATETIME NOT NULL CONSTRAINT DF_TenantBusinessProfiles_CreatedAt DEFAULT GETDATE() WITH VALUES;
    IF COL_LENGTH('dbo.TenantBusinessProfiles', 'UpdatedAt') IS NULL ALTER TABLE dbo.TenantBusinessProfiles ADD UpdatedAt DATETIME NULL;
END
GO

IF OBJECT_ID('dbo.TenantBusinessProfiles', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_TenantBusinessProfiles_TenantId' AND object_id = OBJECT_ID('dbo.TenantBusinessProfiles'))
BEGIN
    CREATE UNIQUE INDEX UX_TenantBusinessProfiles_TenantId
        ON dbo.TenantBusinessProfiles(TenantId);
END
GO
IF OBJECT_ID('dbo.CustomerConversationStates', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.CustomerConversationStates', 'CurrentFlowKey') IS NULL
        ALTER TABLE dbo.CustomerConversationStates ADD CurrentFlowKey NVARCHAR(100) NULL;
END
GO

IF OBJECT_ID('dbo.IndustryFlowTemplates', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.IndustryFlowTemplates
    (
        TemplateId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Industry NVARCHAR(100) NOT NULL,
        OptionNumber INT NOT NULL,
        FlowKey NVARCHAR(100) NOT NULL,
        FlowTitle NVARCHAR(150) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_IndustryFlowTemplates_IsActive DEFAULT 1,
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_IndustryFlowTemplates_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL
    );

    CREATE INDEX IX_IndustryFlowTemplates_Industry_OptionNumber_FlowKey
        ON dbo.IndustryFlowTemplates(Industry, OptionNumber, FlowKey);
END
GO

IF OBJECT_ID('dbo.IndustryFlowSteps', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.IndustryFlowSteps
    (
        StepId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TemplateId INT NOT NULL,
        StepKey NVARCHAR(100) NOT NULL,
        StepOrder INT NOT NULL,
        BotQuestionTemplate NVARCHAR(MAX) NOT NULL,
        ExpectedInputType NVARCHAR(100) NULL,
        SaveAsField NVARCHAR(100) NULL,
        NextStepKey NVARCHAR(100) NULL,
        IsCompletionStep BIT NOT NULL CONSTRAINT DF_IndustryFlowSteps_IsCompletionStep DEFAULT 0,
        IsActive BIT NOT NULL CONSTRAINT DF_IndustryFlowSteps_IsActive DEFAULT 1,
        CONSTRAINT FK_IndustryFlowSteps_IndustryFlowTemplates FOREIGN KEY (TemplateId) REFERENCES dbo.IndustryFlowTemplates(TemplateId)
    );

    CREATE INDEX IX_IndustryFlowSteps_TemplateId_StepOrder
        ON dbo.IndustryFlowSteps(TemplateId, StepOrder);
END
GO

IF OBJECT_ID('dbo.TenantFlowCustomizations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantFlowCustomizations
    (
        CustomizationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        Industry NVARCHAR(100) NOT NULL,
        OptionNumber INT NOT NULL,
        FlowKey NVARCHAR(100) NOT NULL,
        CustomBotQuestion NVARCHAR(MAX) NULL,
        CustomFinalMessage NVARCHAR(MAX) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_TenantFlowCustomizations_IsActive DEFAULT 1,
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_TenantFlowCustomizations_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_TenantFlowCustomizations_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE UNIQUE INDEX UX_TenantFlowCustomizations_Tenant_Industry_Option_Flow
        ON dbo.TenantFlowCustomizations(TenantId, Industry, OptionNumber, FlowKey);
END
GO

