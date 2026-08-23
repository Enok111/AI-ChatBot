IF OBJECT_ID('dbo.TenantBookingHandoffSettings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantBookingHandoffSettings
    (
        TenantBookingHandoffSettingsId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TenantId INT NOT NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_TenantBookingHandoffSettings_IsEnabled DEFAULT 0,
        ProviderName NVARCHAR(100) NOT NULL CONSTRAINT DF_TenantBookingHandoffSettings_ProviderName DEFAULT 'Business',
        ServiceName NVARCHAR(150) NULL,
        BookingUrl NVARCHAR(1000) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_TenantBookingHandoffSettings_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT FK_TenantBookingHandoffSettings_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );
END;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = 'IX_TenantBookingHandoffSettings_TenantId'
      AND object_id = OBJECT_ID('dbo.TenantBookingHandoffSettings')
)
BEGIN
    CREATE UNIQUE INDEX IX_TenantBookingHandoffSettings_TenantId
    ON dbo.TenantBookingHandoffSettings(TenantId);
END;

