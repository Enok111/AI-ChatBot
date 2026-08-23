USE WhatsAppAIBusinessDB;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = 'SuperAdmin')
    INSERT INTO dbo.Roles (RoleName) VALUES ('SuperAdmin');

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = 'Tenant')
    INSERT INTO dbo.Roles (RoleName) VALUES ('Tenant');
GO
