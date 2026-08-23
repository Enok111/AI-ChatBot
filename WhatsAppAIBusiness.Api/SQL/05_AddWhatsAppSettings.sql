IF NOT EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE name = 'WhatsAppSettings'
      AND schema_id = SCHEMA_ID('dbo')
)
BEGIN
    CREATE TABLE dbo.WhatsAppSettings
    (
        WhatsAppSettingId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        PhoneNumberId NVARCHAR(100) NOT NULL,
        WhatsAppBusinessAccountId NVARCHAR(100) NULL,
        AccessToken NVARCHAR(MAX) NOT NULL,
        VerifyToken NVARCHAR(200) NOT NULL,
        WebhookUrl NVARCHAR(500) NULL,
        IsConnected BIT NOT NULL CONSTRAINT DF_WhatsAppSettings_IsConnected DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_WhatsAppSettings_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT FK_WhatsAppSettings_Tenants
            FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE UNIQUE INDEX IX_WhatsAppSettings_TenantId
        ON dbo.WhatsAppSettings(TenantId);

    CREATE INDEX IX_WhatsAppSettings_VerifyToken
        ON dbo.WhatsAppSettings(VerifyToken);

    CREATE INDEX IX_WhatsAppSettings_PhoneNumberId
        ON dbo.WhatsAppSettings(PhoneNumberId);
END;
