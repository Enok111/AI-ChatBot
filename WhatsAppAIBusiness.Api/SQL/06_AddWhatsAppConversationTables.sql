IF NOT EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE name = 'WhatsAppCustomers'
      AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.WhatsAppCustomers
    (
        WhatsAppCustomerId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        PhoneNumber NVARCHAR(30) NOT NULL,
        ProfileName NVARCHAR(150) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_WhatsAppCustomers_CreatedAt DEFAULT GETDATE(),
        CONSTRAINT FK_WhatsAppCustomers_Tenants
            FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId),
        CONSTRAINT UQ_WhatsAppCustomers_TenantId_PhoneNumber
            UNIQUE (TenantId, PhoneNumber)
    );
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE name = 'WhatsAppConversations'
      AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.WhatsAppConversations
    (
        WhatsAppConversationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        WhatsAppCustomerId INT NOT NULL,
        LastMessageAt DATETIME2 NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_WhatsAppConversations_Status DEFAULT 'Open',
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_WhatsAppConversations_CreatedAt DEFAULT GETDATE(),
        CONSTRAINT FK_WhatsAppConversations_Tenants
            FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId),
        CONSTRAINT FK_WhatsAppConversations_WhatsAppCustomers
            FOREIGN KEY (WhatsAppCustomerId) REFERENCES dbo.WhatsAppCustomers(WhatsAppCustomerId)
    );

    CREATE INDEX IX_WhatsAppConversations_TenantId_Status
        ON dbo.WhatsAppConversations(TenantId, Status);

    CREATE INDEX IX_WhatsAppConversations_WhatsAppCustomerId
        ON dbo.WhatsAppConversations(WhatsAppCustomerId);
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE name = 'WhatsAppMessages'
      AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.WhatsAppMessages
    (
        WhatsAppMessageId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        WhatsAppConversationId INT NOT NULL,
        Direction NVARCHAR(20) NOT NULL,
        SenderType NVARCHAR(20) NOT NULL,
        MessageText NVARCHAR(MAX) NOT NULL,
        MetaMessageId NVARCHAR(200) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_WhatsAppMessages_CreatedAt DEFAULT GETDATE(),
        CONSTRAINT FK_WhatsAppMessages_Tenants
            FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId),
        CONSTRAINT FK_WhatsAppMessages_WhatsAppConversations
            FOREIGN KEY (WhatsAppConversationId) REFERENCES dbo.WhatsAppConversations(WhatsAppConversationId)
    );

    CREATE INDEX IX_WhatsAppMessages_TenantId_CreatedAt
        ON dbo.WhatsAppMessages(TenantId, CreatedAt DESC);

    CREATE INDEX IX_WhatsAppMessages_WhatsAppConversationId
        ON dbo.WhatsAppMessages(WhatsAppConversationId);
END;