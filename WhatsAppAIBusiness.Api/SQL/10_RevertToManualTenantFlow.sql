-- Revert account state to the manual SuperAdmin-created tenant flow.
-- Safe script: does not drop tables, delete users, delete tenants, or touch WhatsApp data.

IF COL_LENGTH('dbo.Users', 'VerificationStatus') IS NOT NULL
BEGIN
    UPDATE dbo.Users
    SET VerificationStatus = 'Verified'
    WHERE VerificationStatus IS NULL
       OR LTRIM(RTRIM(VerificationStatus)) = ''
       OR VerificationStatus IN ('PendingApproval', 'PendingEmailVerification', 'Rejected');
END;

IF COL_LENGTH('dbo.Tenants', 'ApprovalStatus') IS NOT NULL
BEGIN
    UPDATE dbo.Tenants
    SET ApprovalStatus = 'Approved'
    WHERE ApprovalStatus IS NULL
       OR LTRIM(RTRIM(ApprovalStatus)) = ''
       OR ApprovalStatus IN ('PendingApproval', 'Rejected');
END;

UPDATE u
SET u.IsActive = 1
FROM dbo.Users u
INNER JOIN dbo.Tenants t ON t.UserId = u.UserId
WHERE t.IsActive = 1
  AND u.IsActive = 0;

UPDATE t
SET t.IsActive = 1
FROM dbo.Tenants t
INNER JOIN dbo.Users u ON u.UserId = t.UserId
WHERE u.IsActive = 1
  AND t.IsActive = 0;