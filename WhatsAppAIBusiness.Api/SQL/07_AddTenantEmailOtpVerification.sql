IF COL_LENGTH('dbo.Users', 'EmailVerifiedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD EmailVerifiedAt DATETIME2 NULL;
END;

IF COL_LENGTH('dbo.Users', 'VerificationStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD VerificationStatus NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Users_VerificationStatus DEFAULT 'Verified';
END;

IF COL_LENGTH('dbo.Users', 'EmailVerificationOtpHash') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD EmailVerificationOtpHash NVARCHAR(500) NULL;
END;

IF COL_LENGTH('dbo.Users', 'EmailVerificationOtpExpiresAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD EmailVerificationOtpExpiresAt DATETIME2 NULL;
END;

IF COL_LENGTH('dbo.Users', 'EmailVerificationOtpAttempts') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD EmailVerificationOtpAttempts INT NOT NULL
            CONSTRAINT DF_Users_EmailVerificationOtpAttempts DEFAULT 0;
END;

UPDATE dbo.Users
SET VerificationStatus = 'Verified'
WHERE VerificationStatus IS NULL OR LTRIM(RTRIM(VerificationStatus)) = '';

IF COL_LENGTH('dbo.Tenants', 'OwnerName') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD OwnerName NVARCHAR(150) NULL;
END;

IF COL_LENGTH('dbo.Tenants', 'CreatedFrom') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants
        ADD CreatedFrom NVARCHAR(50) NULL
            CONSTRAINT DF_Tenants_CreatedFrom DEFAULT 'Manual';
END;

UPDATE dbo.Tenants
SET CreatedFrom = 'Manual'
WHERE CreatedFrom IS NULL OR LTRIM(RTRIM(CreatedFrom)) = '';