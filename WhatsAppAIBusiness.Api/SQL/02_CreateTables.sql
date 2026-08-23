USE WhatsAppAIBusinessDB;
GO

IF OBJECT_ID('dbo.TestChatMessages', 'U') IS NOT NULL DROP TABLE dbo.TestChatMessages;
IF OBJECT_ID('dbo.AISettings', 'U') IS NOT NULL DROP TABLE dbo.AISettings;
IF OBJECT_ID('dbo.BusinessKnowledgeAnswers', 'U') IS NOT NULL DROP TABLE dbo.BusinessKnowledgeAnswers;
IF OBJECT_ID('dbo.BusinessKnowledgeQuestions', 'U') IS NOT NULL DROP TABLE dbo.BusinessKnowledgeQuestions;
IF OBJECT_ID('dbo.Tenants', 'U') IS NOT NULL DROP TABLE dbo.Tenants;
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID('dbo.Roles', 'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(50) UNIQUE NOT NULL
);

CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(500) NOT NULL,
    RoleId INT NOT NULL,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId)
);

CREATE TABLE dbo.Tenants (
    TenantId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    BusinessName NVARCHAR(200) NOT NULL,
    BusinessType NVARCHAR(150) NULL,
    ContactNumber NVARCHAR(30) NULL,
    Address NVARCHAR(500) NULL,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT FK_Tenants_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId)
);

CREATE TABLE dbo.BusinessKnowledgeQuestions (
    QuestionId INT IDENTITY(1,1) PRIMARY KEY,
    Category NVARCHAR(100) NOT NULL,
    QuestionText NVARCHAR(500) NOT NULL,
    DisplayOrder INT NOT NULL,
    IsActive BIT DEFAULT 1
);

CREATE TABLE dbo.BusinessKnowledgeAnswers (
    AnswerId INT IDENTITY(1,1) PRIMARY KEY,
    TenantId INT NOT NULL,
    QuestionId INT NOT NULL,
    AnswerText NVARCHAR(MAX) NULL,
    UpdatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT FK_BusinessKnowledgeAnswers_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId),
    CONSTRAINT FK_BusinessKnowledgeAnswers_Questions FOREIGN KEY (QuestionId) REFERENCES dbo.BusinessKnowledgeQuestions(QuestionId),
    CONSTRAINT UQ_BusinessKnowledgeAnswers_Tenant_Question UNIQUE (TenantId, QuestionId)
);

CREATE TABLE dbo.AISettings (
    AISettingId INT IDENTITY(1,1) PRIMARY KEY,
    TenantId INT NOT NULL,
    LanguageMode NVARCHAR(50) DEFAULT 'Tamil-English',
    ReplyTone NVARCHAR(50) DEFAULT 'Friendly',
    UseEmojis BIT DEFAULT 1,
    UnknownAnswerMessage NVARCHAR(500) NULL,
    WelcomeMessage NVARCHAR(500) NULL,
    CONSTRAINT FK_AISettings_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
);

CREATE TABLE dbo.TestChatMessages (
    MessageId INT IDENTITY(1,1) PRIMARY KEY,
    TenantId INT NOT NULL,
    SenderType NVARCHAR(20) NOT NULL,
    MessageText NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 DEFAULT GETDATE(),
    CONSTRAINT FK_TestChatMessages_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
);
GO
