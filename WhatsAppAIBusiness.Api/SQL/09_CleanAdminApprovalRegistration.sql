IF COL_LENGTH('dbo.Users', 'VerificationStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD VerificationStatus NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Users_VerificationStatus DEFAULT 'Verified';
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

IF COL_LENGTH('dbo.Tenants', 'ApprovalStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants
        ADD ApprovalStatus NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Tenants_ApprovalStatus DEFAULT 'Approved';
END;

IF COL_LENGTH('dbo.Tenants', 'RejectionReason') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD RejectionReason NVARCHAR(500) NULL;
END;

IF COL_LENGTH('dbo.Tenants', 'ApprovedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD ApprovedAt DATETIME2 NULL;
END;

IF COL_LENGTH('dbo.Tenants', 'RejectedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD RejectedAt DATETIME2 NULL;
END;

UPDATE dbo.Tenants
SET ApprovalStatus = 'Approved'
WHERE ApprovalStatus IS NULL OR LTRIM(RTRIM(ApprovalStatus)) = '';

UPDATE dbo.Tenants
SET CreatedFrom = 'Manual'
WHERE CreatedFrom IS NULL OR LTRIM(RTRIM(CreatedFrom)) = '';