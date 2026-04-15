-- FILE        : 02_CreateTables.sql
-- PROJECT     : Secure Client–Server Application
-- PROGRAMMERS : Cy Iver Torrefranca, Tuan Thanh Nguyen, Ritik Sanjiv Vyas
-- DESCRIPTION :
--   Second script to run. Creates all application tables in the
--   InventoryCataloguing database in dependency order:
--     1. Users
--     2. Residences  (FK → Users)
--     3. Rooms        (FK → Residences)
--     4. Categories   (standalone lookup)
--     5. Items        (FK → Rooms, FK → Categories)
--     6. AuditLogs    (FK → Users)
--
--   Each table is created only if it does not already exist so this
--   script is safe to re-run without dropping data.

USE InventoryCataloguing;
GO

-- USERS
-- Stores registered user accounts.
-- PasswordHash stores only the BCrypt hash — never plain text.
-- UpdatedAt is NOT NULL; initialised to CreatedAt and updated on profile changes.
-- Role: 'User' (default) or 'Admin' — drives RBAC via [Authorize(Roles=...)].
-- IsLocked / LockoutEnd / FailedLoginAttempts implement brute-force account lockout:
--   5 consecutive failed logins lock the account for 15 minutes (auto-unlocks on expiry).
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        UserId               INT            NOT NULL IDENTITY(1,1) PRIMARY KEY,
        UserName             VARCHAR(50)    NOT NULL,
        Email                VARCHAR(256)   NOT NULL,
        PasswordHash         VARCHAR(60)    NOT NULL,
        FirstName            VARCHAR(50)    NOT NULL,
        LastName             VARCHAR(50)    NOT NULL,
        PhoneNumber          VARCHAR(20)    NULL,
        Role                 NVARCHAR(20)   NOT NULL DEFAULT 'User',
        IsLocked             BIT            NOT NULL DEFAULT 0,
        LockoutEnd           DATETIME2      NULL,
        FailedLoginAttempts  INT            NOT NULL DEFAULT 0,
        ProfilePicturePath   NVARCHAR(500)  NULL,
        CreatedAt            DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt            DATETIME2      NOT NULL DEFAULT GETUTCDATE(),

        -- Unique email constraint — duplicate registration is rejected at DB level
        CONSTRAINT UQ_Users_Email UNIQUE (Email)
    );
    PRINT 'Table Users created.';
END
ELSE
    PRINT 'Table Users already exists — skipped.';
GO

-- RESIDENCES
-- Each residence belongs to one user (one-to-many).
-- IsDeleted supports soft-delete — rows are never physically removed.
-- Cascade on physical delete of parent User (should not normally occur).
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Residences')
BEGIN
    CREATE TABLE Residences (
        ResidenceId    INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
        UserId         INT             NOT NULL,
        AddressLine1   VARCHAR(200)    NOT NULL,
        AddressLine2   VARCHAR(100)    NULL,
        City           VARCHAR(100)    NOT NULL,
        Province       VARCHAR(50)     NOT NULL,
        PostalCode     VARCHAR(7)      NOT NULL,
        Country        VARCHAR(50)     NOT NULL DEFAULT 'Canada',
        ResidenceType  VARCHAR(50)     NULL,
        YearBuilt      INT             NULL,
        SquareFootage  DECIMAL(10,2)   NULL,
        IsDeleted      BIT             NOT NULL DEFAULT 0,
        CreatedAt      DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt      DATETIME2       NULL,

        CONSTRAINT FK_Residences_Users
            FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
    );
    PRINT 'Table Residences created.';
END
ELSE
    PRINT 'Table Residences already exists — skipped.';
GO

-- ROOMS
-- Each room belongs to one residence.
-- FloorLevel convention: 0 = basement, 1 = ground floor, 2+ = upper floors.
-- Soft-deleting a room must also soft-delete its items (handled in application layer).
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Rooms')
BEGIN
    CREATE TABLE Rooms (
        RoomId       INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
        ResidenceId  INT           NOT NULL,
        RoomName     VARCHAR(100)  NOT NULL,
        FloorLevel   INT           NULL,
        Notes        VARCHAR(500)  NULL,
        IsDeleted    BIT           NOT NULL DEFAULT 0,
        CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt    DATETIME2     NULL,

        CONSTRAINT FK_Rooms_Residences
            FOREIGN KEY (ResidenceId) REFERENCES Residences(ResidenceId) ON DELETE CASCADE
    );
    PRINT 'Table Rooms created.';
END
ELSE
    PRINT 'Table Rooms already exists — skipped.';
GO

-- CATEGORIES
-- Static lookup table. Rows are seeded in 03_SeedCategories.sql.
-- No soft-delete — categories are reference data managed outside the app.
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories')
BEGIN
    CREATE TABLE Categories (
        CategoryId  INT           NOT NULL IDENTITY(1,1) PRIMARY KEY,
        Name        VARCHAR(50)   NOT NULL,
        Description VARCHAR(200)  NULL
    );
    PRINT 'Table Categories created.';
END
ELSE
    PRINT 'Table Categories already exists — skipped.';
GO

-- ITEMS
-- Each item belongs to one room and optionally one category.
-- CategoryId is nullable — SET NULL when a category is deleted preserves the item.
-- Condition is constrained to: new, good, fair, poor.
-- ReceiptImagePath: web-relative path to uploaded receipt/photo (GUID filename, server-validated).
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Items')
BEGIN
    CREATE TABLE Items (
        ItemId            INT            NOT NULL IDENTITY(1,1) PRIMARY KEY,
        RoomId            INT            NOT NULL,
        CategoryId        INT            NULL,
        ItemName          VARCHAR(100)   NOT NULL,
        Brand             VARCHAR(100)   NULL,
        ModelNumber       VARCHAR(100)   NULL,
        SerialNumber      VARCHAR(100)   NULL,
        PurchaseDate      DATE           NULL,
        PurchasePrice     DECIMAL(18,2)  NULL,
        EstimatedValue    DECIMAL(18,2)  NULL,
        Condition         VARCHAR(20)    NOT NULL
            CONSTRAINT CK_Items_Condition CHECK (Condition IN ('new','good','fair','poor')),
        Description       VARCHAR(500)   NULL,
        ReceiptImagePath  NVARCHAR(500)  NULL,
        IsDeleted         BIT            NOT NULL DEFAULT 0,
        CreatedAt         DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        UpdatedAt         DATETIME2      NULL,

        CONSTRAINT FK_Items_Rooms
            FOREIGN KEY (RoomId) REFERENCES Rooms(RoomId) ON DELETE CASCADE,

        -- SET NULL preserves the item record when a category is removed
        CONSTRAINT FK_Items_Categories
            FOREIGN KEY (CategoryId) REFERENCES Categories(CategoryId) ON DELETE SET NULL
    );
    PRINT 'Table Items created.';
END
ELSE
    PRINT 'Table Items already exists — skipped.';
GO

-- AUDIT LOGS
-- Write-only table populated by the application on every data-mutating operation.
-- ChangedData stores a JSON snapshot of the affected record at the time of change.
-- IpAddress / UserAgent: captured from HttpContext for forensic traceability (OWASP A09).
-- Action includes LOCK / UNLOCK for account lockout events (admin actions).
-- RESTRICT on User delete — audit records must survive account deletion.
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
BEGIN
    CREATE TABLE AuditLogs (
        AuditId     INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
        UserId      INT             NOT NULL,
        TableName   VARCHAR(50)     NOT NULL,
        RecordId    INT             NOT NULL,
        Action      VARCHAR(20)     NOT NULL
            CONSTRAINT CK_AuditLogs_Action
                CHECK (Action IN (
                    'CREATE','UPDATE','DELETE',
                    'LOCK','UNLOCK',
                    'VIEW',
                    'ADMIN_LOGIN',   -- admin-role sign-in (break-glass equivalent)
                    'CRED_STUFF',    -- credential stuffing pattern from an IP
                    'BOLA',          -- cross-user resource probe (broken object-level auth)
                    'INPUT_PROBE',   -- SQLi / XSS pattern detected in request
                    'RATE_LIMIT',    -- API rate limit exceeded
                    'PRIV_ESC',      -- user promoted to Admin (privilege escalation event)
                    'BOT_DETECT'     -- non-human User-Agent on API endpoint
                )),
        ChangedData VARCHAR(MAX)    NULL,
        IpAddress   NVARCHAR(45)    NULL,
        UserAgent   NVARCHAR(500)   NULL,
        OccurredAt  DATETIME2       NOT NULL DEFAULT GETUTCDATE(),

        -- RESTRICT: do not cascade-delete audit records if user is deleted
        CONSTRAINT FK_AuditLogs_Users
            FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE NO ACTION
    );
    PRINT 'Table AuditLogs created.';
END
ELSE
    PRINT 'Table AuditLogs already exists — skipped.';
GO

PRINT '02_CreateTables.sql complete.';
GO
