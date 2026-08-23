/* =========================================================
   WhatsApp AI Business Assistant Platform
   GENERIC BUSINESS PLATFORM SQL FIX
   Purpose:
   - Do not delete old 100/200 questions
   - Convert old questions into Master Question Bank
   - Add Common + BusinessType questions
   - Fix saloon tenant showing Book Playzone
   - Make ActionHandoffs tenant/business-type friendly
   ========================================================= */

USE WhatsAppAIBusinessDB;
GO

/* =========================================================
   1. TENANTS: Add generic business setup columns
   ========================================================= */

IF COL_LENGTH('dbo.Tenants', 'BusinessType') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD BusinessType NVARCHAR(150) NULL;
END
GO

IF COL_LENGTH('dbo.Tenants', 'Industry') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD Industry NVARCHAR(150) NULL;
END
GO

IF COL_LENGTH('dbo.Tenants', 'BusinessDescription') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants ADD BusinessDescription NVARCHAR(1000) NULL;
END
GO

IF COL_LENGTH('dbo.Tenants', 'SetupStatus') IS NULL
BEGIN
    ALTER TABLE dbo.Tenants
    ADD SetupStatus NVARCHAR(50) NULL
        CONSTRAINT DF_Tenants_SetupStatus DEFAULT 'Manual';
END
GO

UPDATE dbo.Tenants
SET SetupStatus = 'Manual'
WHERE SetupStatus IS NULL OR LTRIM(RTRIM(SetupStatus)) = '';
GO


/* =========================================================
   2. Auto-detect BusinessType from BusinessName
   ========================================================= */

UPDATE dbo.Tenants
SET BusinessType = 'Salon',
    Industry = COALESCE(NULLIF(Industry, ''), 'Beauty and Personal Care'),
    BusinessDescription = COALESCE(
        NULLIF(BusinessDescription, ''),
        'Salon business for appointments, haircuts, beauty services, prices, opening hours and customer support'
    )
WHERE LOWER(BusinessName) LIKE '%salon%'
   OR LOWER(BusinessName) LIKE '%saloon%';
GO

UPDATE dbo.Tenants
SET BusinessType = 'Playzone',
    Industry = COALESCE(NULLIF(Industry, ''), 'Kids Entertainment'),
    BusinessDescription = COALESCE(
        NULLIF(BusinessDescription, ''),
        'Kids indoor playzone and booking business'
    )
WHERE LOWER(BusinessName) LIKE '%justkids%'
   OR LOWER(BusinessName) LIKE '%jas kids%'
   OR LOWER(BusinessName) LIKE '%jaskids%'
   OR LOWER(BusinessName) LIKE '%playzone%'
   OR LOWER(BusinessName) LIKE '%play zone%';
GO

UPDATE dbo.Tenants
SET BusinessType = 'Restaurant',
    Industry = COALESCE(NULLIF(Industry, ''), 'Food and Beverage'),
    BusinessDescription = COALESCE(
        NULLIF(BusinessDescription, ''),
        'Restaurant business for menu, food orders, delivery, prices and customer support'
    )
WHERE LOWER(BusinessName) LIKE '%restaurant%'
   OR LOWER(BusinessName) LIKE '%cafe%'
   OR LOWER(BusinessName) LIKE '%food%';
GO

UPDATE dbo.Tenants
SET BusinessType = 'Hotel',
    Industry = COALESCE(NULLIF(Industry, ''), 'Hospitality'),
    BusinessDescription = COALESCE(
        NULLIF(BusinessDescription, ''),
        'Hotel business for room reservations, room types, prices, facilities and customer support'
    )
WHERE LOWER(BusinessName) LIKE '%hotel%'
   OR LOWER(BusinessName) LIKE '%resort%'
   OR LOWER(BusinessName) LIKE '%room%';
GO

UPDATE dbo.Tenants
SET BusinessType = 'Tuition',
    Industry = COALESCE(NULLIF(Industry, ''), 'Education'),
    BusinessDescription = COALESCE(
        NULLIF(BusinessDescription, ''),
        'Tuition or education business for class details, subjects, fees, schedules and student joining support'
    )
WHERE LOWER(BusinessName) LIKE '%tuition%'
   OR LOWER(BusinessName) LIKE '%class%'
   OR LOWER(BusinessName) LIKE '%academy%';
GO

UPDATE dbo.Tenants
SET BusinessType = 'Custom'
WHERE BusinessType IS NULL OR LTRIM(RTRIM(BusinessType)) = '';
GO


/* =========================================================
   3. BusinessKnowledgeQuestions: Add master-bank columns
   Existing table has Category, QuestionText, DisplayOrder, IsActive.
   We add BusinessType, SortOrder, IsCommon, IsRequired.
   ========================================================= */

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'BusinessType') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions ADD BusinessType NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'SortOrder') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions
    ADD SortOrder INT NOT NULL
        CONSTRAINT DF_BusinessKnowledgeQuestions_SortOrder DEFAULT 0;
END
GO

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'IsCommon') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions
    ADD IsCommon BIT NOT NULL
        CONSTRAINT DF_BusinessKnowledgeQuestions_IsCommon DEFAULT 0;
END
GO

IF COL_LENGTH('dbo.BusinessKnowledgeQuestions', 'IsRequired') IS NULL
BEGIN
    ALTER TABLE dbo.BusinessKnowledgeQuestions
    ADD IsRequired BIT NOT NULL
        CONSTRAINT DF_BusinessKnowledgeQuestions_IsRequired DEFAULT 0;
END
GO


/* =========================================================
   4. Fix wrong old seed question if exists
   ========================================================= */

UPDATE dbo.BusinessKnowledgeQuestions
SET QuestionText = 'What is your business name?'
WHERE QuestionText = 'Who is Anastika Boyfriend?';
GO


/* =========================================================
   5. Convert old 100/200 questions into GeneralBank
   This keeps old questions, but prevents all tenants getting everything.
   Backend should return only:
   BusinessType = 'Common'
   OR BusinessType = tenant.BusinessType
   ========================================================= */

UPDATE dbo.BusinessKnowledgeQuestions
SET BusinessType = 'GeneralBank',
    IsCommon = 0
WHERE BusinessType IS NULL
   OR LTRIM(RTRIM(BusinessType)) = ''
   OR BusinessType = 'Common';
GO

UPDATE dbo.BusinessKnowledgeQuestions
SET Category = 'General'
WHERE Category IS NULL OR LTRIM(RTRIM(Category)) = '';
GO

UPDATE dbo.BusinessKnowledgeQuestions
SET SortOrder = DisplayOrder
WHERE SortOrder = 0
  AND DisplayOrder IS NOT NULL
  AND DisplayOrder <> 0;
GO


/* =========================================================
   6. BusinessTypeQuestionTemplates table
   ========================================================= */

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


/* =========================================================
   7. Seed clean Common + business-type questions
   ========================================================= */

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
-- Common
('Common', 'What is your business name?', 'Business Basic Details', 10, 1),
('Common', 'What type of business do you run?', 'Business Basic Details', 20, 1),
('Common', 'What services do you offer?', 'Business Basic Details', 30, 1),
('Common', 'What are your opening hours?', 'Working Hours', 40, 1),
('Common', 'Where are you located?', 'Location', 50, 1),
('Common', 'What is your contact number?', 'Contact', 60, 1),
('Common', 'What payment methods do you accept?', 'Payment', 70, 0),
('Common', 'What should AI say if it does not know the answer?', 'AI Support Rules', 80, 1),

-- Salon
('Salon', 'How can customers book an appointment?', 'Salon', 110, 1),
('Salon', 'What salon services do you provide?', 'Salon', 120, 1),
('Salon', 'What are your service prices?', 'Salon', 130, 0),
('Salon', 'Do you accept walk-ins?', 'Salon', 140, 0),
('Salon', 'What staff or stylist details should customers know?', 'Salon', 150, 0),

-- Restaurant
('Restaurant', 'What food items or menu categories do you offer?', 'Restaurant', 210, 1),
('Restaurant', 'Do you provide delivery?', 'Restaurant', 220, 0),
('Restaurant', 'How can customers place an order?', 'Restaurant', 230, 1),
('Restaurant', 'What are your popular items?', 'Restaurant', 240, 0),
('Restaurant', 'Do you accept cash on delivery or online payment?', 'Restaurant', 250, 0),

-- Playzone
('Playzone', 'How can customers book a playzone slot?', 'Playzone', 310, 1),
('Playzone', 'What age group is allowed?', 'Playzone', 320, 0),
('Playzone', 'What is the price or package?', 'Playzone', 330, 0),
('Playzone', 'How many kids can join per slot?', 'Playzone', 340, 0),
('Playzone', 'What rules should parents know?', 'Playzone', 350, 0),

-- Hotel
('Hotel', 'What room types are available?', 'Hotel', 410, 1),
('Hotel', 'How can customers reserve rooms?', 'Hotel', 420, 1),
('Hotel', 'What are check-in and check-out times?', 'Hotel', 430, 0),
('Hotel', 'What facilities are available?', 'Hotel', 440, 0),
('Hotel', 'What payment or cancellation rules apply?', 'Hotel', 450, 0),

-- Tuition
('Tuition', 'What subjects do you teach?', 'Tuition', 510, 1),
('Tuition', 'What grades or age groups do you support?', 'Tuition', 520, 0),
('Tuition', 'What are the class schedules?', 'Tuition', 530, 0),
('Tuition', 'What are the fees?', 'Tuition', 540, 0),
('Tuition', 'How can students join?', 'Tuition', 550, 1),

-- Retail
('Retail', 'What products do you sell?', 'Retail', 610, 1),
('Retail', 'Do you have product categories?', 'Retail', 620, 0),
('Retail', 'How can customers place an order?', 'Retail', 630, 1),
('Retail', 'Do you provide delivery or pickup?', 'Retail', 640, 0),
('Retail', 'What are your return or exchange rules?', 'Retail', 650, 0),

-- Healthcare
('Healthcare', 'How can customers book an appointment?', 'Healthcare', 710, 1),
('Healthcare', 'What services or treatments do you provide?', 'Healthcare', 720, 1),
('Healthcare', 'What are your consultation times?', 'Healthcare', 730, 0),
('Healthcare', 'What details should customers provide before visiting?', 'Healthcare', 740, 0),
('Healthcare', 'When should AI connect customers to staff?', 'Healthcare', 750, 1);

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
      AND COALESCE(NULLIF(LTRIM(RTRIM(existing.BusinessType)), ''), 'GeneralBank') = q.BusinessType
);

INSERT INTO dbo.BusinessTypeQuestionTemplates
(
    BusinessType,
    QuestionText,
    Category,
    SortOrder,
    IsRequired,
    IsActive
)
SELECT
    q.BusinessType,
    q.QuestionText,
    q.Category,
    q.SortOrder,
    q.IsRequired,
    1
FROM @Questions q
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.BusinessTypeQuestionTemplates existing
    WHERE existing.BusinessType = q.BusinessType
      AND LOWER(LTRIM(RTRIM(existing.QuestionText))) = LOWER(LTRIM(RTRIM(q.QuestionText)))
);
GO


/* =========================================================
   8. ActionHandoffs table
   Generic replacement for JustKids-only booking handoff
   ========================================================= */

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
        CONSTRAINT FK_ActionHandoffs_Tenants
            FOREIGN KEY (TenantId) REFERENCES dbo.Tenants(TenantId)
    );

    CREATE INDEX IX_ActionHandoffs_TenantId_ActionType
        ON dbo.ActionHandoffs(TenantId, ActionType);
END
GO


/* =========================================================
   9. Migrate old TenantBookingHandoffSettings into ActionHandoffs
   Does not duplicate.
   ========================================================= */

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
        CASE
            WHEN t.BusinessType = 'Salon' THEN 'Appointment'
            WHEN t.BusinessType = 'Restaurant' THEN 'Order'
            WHEN t.BusinessType = 'Hotel' THEN 'Booking'
            WHEN t.BusinessType = 'Tuition' THEN 'Enrollment'
            WHEN t.BusinessType = 'Retail' THEN 'Order'
            WHEN t.BusinessType = 'Healthcare' THEN 'Appointment'
            ELSE 'Booking'
        END AS ActionType,
        CASE
            WHEN t.BusinessType = 'Salon' THEN 'Book Appointment'
            WHEN t.BusinessType = 'Restaurant' THEN 'Order Food'
            WHEN t.BusinessType = 'Hotel' THEN 'Reserve Room'
            WHEN t.BusinessType = 'Tuition' THEN 'Join Class'
            WHEN t.BusinessType = 'Retail' THEN 'Order Products'
            WHEN t.BusinessType = 'Healthcare' THEN 'Book Appointment'
            WHEN t.BusinessType = 'Playzone' THEN 'Book Playzone'
            ELSE 'Contact Staff'
        END AS Label,
        CASE
            WHEN t.BusinessType = 'Salon' THEN 'Salon Appointment Booking'
            WHEN t.BusinessType = 'Restaurant' THEN 'Food Ordering'
            WHEN t.BusinessType = 'Hotel' THEN 'Room Reservation'
            WHEN t.BusinessType = 'Tuition' THEN 'Class Enrollment'
            WHEN t.BusinessType = 'Retail' THEN 'Product Ordering'
            WHEN t.BusinessType = 'Healthcare' THEN 'Healthcare Appointment'
            WHEN t.BusinessType = 'Playzone' THEN COALESCE(NULLIF(b.ServiceName, ''), 'Kids Playzone Booking')
            ELSE COALESCE(NULLIF(b.ServiceName, ''), 'Customer Support')
        END AS ServiceName,
        CASE
            WHEN t.BusinessType = 'Playzone' THEN b.BookingUrl
            ELSE ''
        END AS ActionUrl,
        CASE
            WHEN t.BusinessType = 'Salon' THEN 'appointment,book,booking,salon,haircut,service'
            WHEN t.BusinessType = 'Restaurant' THEN 'order,menu,food,delivery,buy'
            WHEN t.BusinessType = 'Hotel' THEN 'room,reserve,reservation,booking,stay'
            WHEN t.BusinessType = 'Tuition' THEN 'join,class,tuition,subject,fees'
            WHEN t.BusinessType = 'Retail' THEN 'order,product,buy,item,delivery'
            WHEN t.BusinessType = 'Healthcare' THEN 'appointment,doctor,clinic,consultation,book'
            WHEN t.BusinessType = 'Playzone' THEN 'book,booking,playzone,play zone,slot,kids,kid,children,reserve'
            ELSE 'contact,staff,help,support'
        END AS TriggerKeywords,
        b.IsEnabled,
        GETDATE(),
        GETDATE()
    FROM dbo.TenantBookingHandoffSettings b
    JOIN dbo.Tenants t ON t.TenantId = b.TenantId
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.ActionHandoffs a
        WHERE a.TenantId = b.TenantId
    );
END
GO


/* =========================================================
   10. Create default ActionHandoff if tenant does not have one
   This helps current AI menu show correct option.
   ========================================================= */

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
    t.TenantId,
    CASE
        WHEN t.BusinessType = 'Salon' THEN 'Appointment'
        WHEN t.BusinessType = 'Restaurant' THEN 'Order'
        WHEN t.BusinessType = 'Hotel' THEN 'Booking'
        WHEN t.BusinessType = 'Tuition' THEN 'Enrollment'
        WHEN t.BusinessType = 'Retail' THEN 'Order'
        WHEN t.BusinessType = 'Healthcare' THEN 'Appointment'
        WHEN t.BusinessType = 'Playzone' THEN 'Booking'
        ELSE 'Contact'
    END,
    CASE
        WHEN t.BusinessType = 'Salon' THEN 'Book Appointment'
        WHEN t.BusinessType = 'Restaurant' THEN 'Order Food'
        WHEN t.BusinessType = 'Hotel' THEN 'Reserve Room'
        WHEN t.BusinessType = 'Tuition' THEN 'Join Class'
        WHEN t.BusinessType = 'Retail' THEN 'Order Products'
        WHEN t.BusinessType = 'Healthcare' THEN 'Book Appointment'
        WHEN t.BusinessType = 'Playzone' THEN 'Book Playzone'
        ELSE 'Contact Staff'
    END,
    CASE
        WHEN t.BusinessType = 'Salon' THEN 'Salon Appointment Booking'
        WHEN t.BusinessType = 'Restaurant' THEN 'Food Ordering'
        WHEN t.BusinessType = 'Hotel' THEN 'Room Reservation'
        WHEN t.BusinessType = 'Tuition' THEN 'Class Enrollment'
        WHEN t.BusinessType = 'Retail' THEN 'Product Ordering'
        WHEN t.BusinessType = 'Healthcare' THEN 'Healthcare Appointment'
        WHEN t.BusinessType = 'Playzone' THEN 'Kids Playzone Booking'
        ELSE 'Customer Support'
    END,
    '',
    CASE
        WHEN t.BusinessType = 'Salon' THEN 'appointment,book,booking,salon,haircut,service'
        WHEN t.BusinessType = 'Restaurant' THEN 'order,menu,food,delivery,buy'
        WHEN t.BusinessType = 'Hotel' THEN 'room,reserve,reservation,booking,stay'
        WHEN t.BusinessType = 'Tuition' THEN 'join,class,tuition,subject,fees'
        WHEN t.BusinessType = 'Retail' THEN 'order,product,buy,item,delivery'
        WHEN t.BusinessType = 'Healthcare' THEN 'appointment,doctor,clinic,consultation,book'
        WHEN t.BusinessType = 'Playzone' THEN 'book,booking,playzone,play zone,slot,kids,kid,children,reserve'
        ELSE 'contact,staff,help,support'
    END,
    1,
    GETDATE(),
    GETDATE()
FROM dbo.Tenants t
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.ActionHandoffs a
    WHERE a.TenantId = t.TenantId
);
GO


/* =========================================================
   11. Fix existing wrong Book Playzone action for non-playzone tenants
   ========================================================= */

UPDATE ah
SET
    ActionType = 'Appointment',
    Label = 'Book Appointment',
    ServiceName = 'Salon Appointment Booking',
    ActionUrl = CASE
        WHEN LOWER(ah.ActionUrl) LIKE '%jaskids%' THEN ''
        WHEN LOWER(ah.ActionUrl) LIKE '%justkids%' THEN ''
        ELSE ah.ActionUrl
    END,
    TriggerKeywords = 'appointment,book,booking,salon,haircut,service',
    IsEnabled = 1,
    UpdatedAt = GETDATE()
FROM dbo.ActionHandoffs ah
JOIN dbo.Tenants t ON t.TenantId = ah.TenantId
WHERE t.BusinessType = 'Salon';
GO

UPDATE ah
SET
    ActionType = 'Order',
    Label = 'Order Food',
    ServiceName = 'Food Ordering',
    ActionUrl = CASE
        WHEN LOWER(ah.ActionUrl) LIKE '%jaskids%' THEN ''
        WHEN LOWER(ah.ActionUrl) LIKE '%justkids%' THEN ''
        ELSE ah.ActionUrl
    END,
    TriggerKeywords = 'order,menu,food,delivery,buy',
    IsEnabled = 1,
    UpdatedAt = GETDATE()
FROM dbo.ActionHandoffs ah
JOIN dbo.Tenants t ON t.TenantId = ah.TenantId
WHERE t.BusinessType = 'Restaurant';
GO

UPDATE ah
SET
    ActionType = 'Booking',
    Label = 'Reserve Room',
    ServiceName = 'Room Reservation',
    ActionUrl = CASE
        WHEN LOWER(ah.ActionUrl) LIKE '%jaskids%' THEN ''
        WHEN LOWER(ah.ActionUrl) LIKE '%justkids%' THEN ''
        ELSE ah.ActionUrl
    END,
    TriggerKeywords = 'room,reserve,reservation,booking,stay',
    IsEnabled = 1,
    UpdatedAt = GETDATE()
FROM dbo.ActionHandoffs ah
JOIN dbo.Tenants t ON t.TenantId = ah.TenantId
WHERE t.BusinessType = 'Hotel';
GO

UPDATE ah
SET
    ActionType = 'Enrollment',
    Label = 'Join Class',
    ServiceName = 'Class Enrollment',
    ActionUrl = CASE
        WHEN LOWER(ah.ActionUrl) LIKE '%jaskids%' THEN ''
        WHEN LOWER(ah.ActionUrl) LIKE '%justkids%' THEN ''
        ELSE ah.ActionUrl
    END,
    TriggerKeywords = 'join,class,tuition,subject,fees',
    IsEnabled = 1,
    UpdatedAt = GETDATE()
FROM dbo.ActionHandoffs ah
JOIN dbo.Tenants t ON t.TenantId = ah.TenantId
WHERE t.BusinessType = 'Tuition';
GO

UPDATE ah
SET
    ActionType = 'Booking',
    Label = 'Book Playzone',
    ServiceName = 'Kids Playzone Booking',
    TriggerKeywords = 'book,booking,playzone,play zone,slot,kids,kid,children,reserve',
    IsEnabled = 1,
    UpdatedAt = GETDATE()
FROM dbo.ActionHandoffs ah
JOIN dbo.Tenants t ON t.TenantId = ah.TenantId
WHERE t.BusinessType = 'Playzone';
GO


/* =========================================================
   12. Optional: Fix old TenantBookingHandoffSettings for salon
   This is only for backward compatibility if backend still reads old table.
   ========================================================= */

IF OBJECT_ID('dbo.TenantBookingHandoffSettings', 'U') IS NOT NULL
BEGIN
    UPDATE b
    SET
        ProviderName = t.BusinessName,
        ServiceName = 'Salon Appointment Booking',
        BookingUrl = CASE
            WHEN LOWER(b.BookingUrl) LIKE '%jaskids%' THEN ''
            WHEN LOWER(b.BookingUrl) LIKE '%justkids%' THEN ''
            ELSE b.BookingUrl
        END,
        UpdatedAt = GETDATE()
    FROM dbo.TenantBookingHandoffSettings b
    JOIN dbo.Tenants t ON t.TenantId = b.TenantId
    WHERE t.BusinessType = 'Salon';
END
GO


/* =========================================================
   13. Diagnostics: Check saloon tenant
   ========================================================= */

SELECT
    t.TenantId,
    t.BusinessName,
    t.BusinessType,
    t.Industry,
    t.BusinessDescription,
    ah.ActionType,
    ah.Label,
    ah.ServiceName,
    ah.ActionUrl,
    ah.TriggerKeywords,
    ah.IsEnabled
FROM dbo.Tenants t
LEFT JOIN dbo.ActionHandoffs ah ON ah.TenantId = t.TenantId
WHERE LOWER(t.BusinessName) LIKE '%salon%'
   OR LOWER(t.BusinessName) LIKE '%saloon%'
ORDER BY t.TenantId DESC;
GO


/* =========================================================
   14. Diagnostics: Question counts by BusinessType
   ========================================================= */

SELECT
    BusinessType,
    COUNT(*) AS TotalQuestions
FROM dbo.BusinessKnowledgeQuestions
GROUP BY BusinessType
ORDER BY BusinessType;
GO


/* =========================================================
   15. Diagnostics: Questions that should show for Salon tenant
   Backend should use same filter:
   BusinessType IN ('Common', @TenantBusinessType)
   ========================================================= */

SELECT
    QuestionId,
    BusinessType,
    Category,
    QuestionText,
    SortOrder,
    IsRequired,
    IsActive
FROM dbo.BusinessKnowledgeQuestions
WHERE IsActive = 1
  AND BusinessType IN ('Common', 'Salon')
ORDER BY
    CASE WHEN BusinessType = 'Common' THEN 0 ELSE 1 END,
    SortOrder,
    QuestionId;
GO


/* =========================================================
   16. Diagnostics: All tenant action handoffs
   ========================================================= */

SELECT
    t.TenantId,
    t.BusinessName,
    t.BusinessType,
    ah.ActionType,
    ah.Label,
    ah.ServiceName,
    ah.ActionUrl,
    ah.TriggerKeywords,
    ah.IsEnabled,
    ah.UpdatedAt
FROM dbo.Tenants t
LEFT JOIN dbo.ActionHandoffs ah ON ah.TenantId = t.TenantId
ORDER BY t.TenantId DESC;
GO






BEGIN TRANSACTION;

BEGIN TRY

    /* 1. Delete WhatsApp messages */
    IF OBJECT_ID('dbo.WhatsAppMessages', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.WhatsAppMessages;
    END

    /* 2. Delete WhatsApp conversations */
    IF OBJECT_ID('dbo.WhatsAppConversations', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.WhatsAppConversations;
    END

    /* 3. Delete WhatsApp customers */
    IF OBJECT_ID('dbo.WhatsAppCustomers', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.WhatsAppCustomers;
    END

    /* 4. Delete test chat messages */
    IF OBJECT_ID('dbo.TestChatMessages', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.TestChatMessages;
    END

    /* 5. Delete tenant AI answers */
    IF OBJECT_ID('dbo.BusinessKnowledgeAnswers', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.BusinessKnowledgeAnswers;
    END

    /* 6. Delete AI settings */
    IF OBJECT_ID('dbo.AISettings', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.AISettings;
    END

    /* 7. Delete WhatsApp settings */
    IF OBJECT_ID('dbo.WhatsAppSettings', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.WhatsAppSettings;
    END

    /* 8. Delete old booking handoff settings */
    IF OBJECT_ID('dbo.TenantBookingHandoffSettings', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.TenantBookingHandoffSettings;
    END

    /* 9. Delete new generic action handoffs */
    IF OBJECT_ID('dbo.ActionHandoffs', 'U') IS NOT NULL
    BEGIN
        DELETE FROM dbo.ActionHandoffs;
    END

    /* 10. Store tenant user ids before deleting tenants */
    DECLARE @TenantUsers TABLE (UserId INT);

    INSERT INTO @TenantUsers (UserId)
    SELECT DISTINCT t.UserId
    FROM dbo.Tenants t;

    /* 11. Delete tenants */
    DELETE FROM dbo.Tenants;

    /* 12. Delete only tenant users, not SuperAdmin */
    DELETE u
    FROM dbo.Users u
    JOIN @TenantUsers tu ON tu.UserId = u.UserId
    JOIN dbo.Roles r ON r.RoleId = u.RoleId
    WHERE r.RoleName = 'Tenant';

    COMMIT TRANSACTION;

    PRINT 'Tenant reset completed successfully. SuperAdmin and master questions are kept.';

END TRY
BEGIN CATCH

    ROLLBACK TRANSACTION;

    PRINT 'Tenant reset failed. No changes committed.';
    PRINT ERROR_MESSAGE();

END CATCH;
GO


/* =========================================================
   Verification
   ========================================================= */

SELECT COUNT(*) AS TotalTenants FROM dbo.Tenants;
SELECT COUNT(*) AS TotalTenantUsers
FROM dbo.Users u
JOIN dbo.Roles r ON r.RoleId = u.RoleId
WHERE r.RoleName = 'Tenant';

SELECT COUNT(*) AS TotalQuestions FROM dbo.BusinessKnowledgeQuestions;

SELECT * FROM dbo.Users;
SELECT * FROM dbo.Roles;
GO

UPDATE dbo.WhatsAppSettings
SET VerifyToken = 'enok_verify_123',
    WebhookUrl = 'https://wrecking-nervy-unsecured.ngrok-free.dev/api/whatsapp/webhook',
    UpdatedAt = GETDATE()
WHERE IsConnected = 1;
GO	

SELECT * FROM WhatsAppSettings;



SELECT 
    WhatsAppSettingId,
    TenantId,
    PhoneNumberId,
    WhatsAppBusinessAccountId,
    LEN(AccessToken) AS AccessTokenLength,
    VerifyToken,
    WebhookUrl,
    IsConnected,
    UpdatedAt
FROM dbo.WhatsAppSettings
ORDER BY UpdatedAt DESC;



DECLARE @TenantId INT = 3; -- un current tenant id
DECLARE @PhoneNumberId NVARCHAR(100) = '1107499012456107';
DECLARE @WabaId NVARCHAR(100) = '28081936298059416';
DECLARE @VerifyToken NVARCHAR(200) = 'enok_verify_123';
DECLARE @WebhookUrl NVARCHAR(500) = 'https://wrecking-nervy-unsecured.ngrok-free.dev/api/whatsapp/webhook';

-- Same real phone number vera tenant-la connected irundha off pannum
UPDATE dbo.WhatsAppSettings
SET IsConnected = 0,
    UpdatedAt = GETDATE()
WHERE PhoneNumberId = @PhoneNumberId;

-- Current tenant-ku real Retail Shop number connect pannum
UPDATE dbo.WhatsAppSettings
SET PhoneNumberId = @PhoneNumberId,
    WhatsAppBusinessAccountId = @WabaId,
    VerifyToken = @VerifyToken,
    WebhookUrl = @WebhookUrl,
    IsConnected = 1,
    UpdatedAt = GETDATE()
WHERE TenantId = @TenantId;

SELECT 
    WhatsAppSettingId,
    TenantId,
    PhoneNumberId,
    WhatsAppBusinessAccountId,
    LEN(AccessToken) AS AccessTokenLength,
    VerifyToken,
    WebhookUrl,
    IsConnected,
    UpdatedAt
FROM dbo.WhatsAppSettings
ORDER BY UpdatedAt DESC;



USE WhatsAppAIBusinessDB;
GO

SELECT TOP 20
    Direction,
    SenderType,
    MessageText,
    MetaMessageId,
    CreatedAt
FROM dbo.WhatsAppMessages
ORDER BY CreatedAt DESC;