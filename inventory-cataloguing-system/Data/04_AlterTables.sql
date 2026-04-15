-- FILE        : 04_AlterTables.sql
-- PROJECT     : Secure Client–Server Application
-- PROGRAMMERS : Cy Iver Torrefranca, Tuan Thanh Nguyen, Ritik Sanjiv Vyas
-- DESCRIPTION :
--   Migration script for databases created before the RBAC / lockout /
--   file-upload / audit-context feature additions.
--   Run AFTER 01_CreateDatabase.sql and 02_CreateTables.sql on any existing
--   InventoryCataloguing database that is missing the new columns.
--
--   Safe to re-run: each ALTER is guarded by an INFORMATION_SCHEMA check.
--
--   New columns added:
--     Users      — Role, IsLocked, LockoutEnd, FailedLoginAttempts
--     Items      — ReceiptImagePath
--     AuditLogs  — IpAddress, UserAgent
--                  (CK_AuditLogs_Action extended to include LOCK / UNLOCK)

USE InventoryCataloguing;
GO

-- USERS: RBAC role and account-lockout fields
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'Role'
)
BEGIN
    ALTER TABLE Users ADD Role NVARCHAR(20) NOT NULL DEFAULT 'User';
    PRINT 'Users.Role added.';
END
ELSE
    PRINT 'Users.Role already exists — skipped.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'IsLocked'
)
BEGIN
    ALTER TABLE Users ADD IsLocked BIT NOT NULL DEFAULT 0;
    PRINT 'Users.IsLocked added.';
END
ELSE
    PRINT 'Users.IsLocked already exists — skipped.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'LockoutEnd'
)
BEGIN
    ALTER TABLE Users ADD LockoutEnd DATETIME2 NULL;
    PRINT 'Users.LockoutEnd added.';
END
ELSE
    PRINT 'Users.LockoutEnd already exists — skipped.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'FailedLoginAttempts'
)
BEGIN
    ALTER TABLE Users ADD FailedLoginAttempts INT NOT NULL DEFAULT 0;
    PRINT 'Users.FailedLoginAttempts added.';
END
ELSE
    PRINT 'Users.FailedLoginAttempts already exists — skipped.';

GO


-- USERS: profile picture path
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'ProfilePicturePath'
)
BEGIN
    ALTER TABLE Users ADD ProfilePicturePath NVARCHAR(500) NULL;
    PRINT 'Users.ProfilePicturePath added.';
END
ELSE
    PRINT 'Users.ProfilePicturePath already exists — skipped.';

GO


-- ITEMS: receipt / photo attachment path
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Items' AND COLUMN_NAME = 'ReceiptImagePath'
)
BEGIN
    ALTER TABLE Items ADD ReceiptImagePath NVARCHAR(500) NULL;
    PRINT 'Items.ReceiptImagePath added.';
END
ELSE
    PRINT 'Items.ReceiptImagePath already exists — skipped.';

GO


-- AUDITLOGS: request-context columns for forensic traceability
IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'AuditLogs' AND COLUMN_NAME = 'IpAddress'
)
BEGIN
    ALTER TABLE AuditLogs ADD IpAddress NVARCHAR(45) NULL;
    PRINT 'AuditLogs.IpAddress added.';
END
ELSE
    PRINT 'AuditLogs.IpAddress already exists — skipped.';

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'AuditLogs' AND COLUMN_NAME = 'UserAgent'
)
BEGIN
    ALTER TABLE AuditLogs ADD UserAgent NVARCHAR(500) NULL;
    PRINT 'AuditLogs.UserAgent added.';
END
ELSE
    PRINT 'AuditLogs.UserAgent already exists — skipped.';

GO


-- AUDITLOGS: extend action check constraint to cover LOCK / UNLOCK
-- Drop existing constraint then recreate with full action list.
IF EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = 'CK_AuditLogs_Action'
)
BEGIN
    ALTER TABLE AuditLogs DROP CONSTRAINT CK_AuditLogs_Action;
    PRINT 'CK_AuditLogs_Action dropped for recreation.';
END

ALTER TABLE AuditLogs
    ADD CONSTRAINT CK_AuditLogs_Action
        CHECK (Action IN (
            'CREATE','UPDATE','DELETE',
            'LOCK','UNLOCK',
            'VIEW',
            'ADMIN_LOGIN',
            'CRED_STUFF',
            'BOLA',
            'INPUT_PROBE',
            'RATE_LIMIT',
            'PRIV_ESC',
            'BOT_DETECT'
        ));
PRINT 'CK_AuditLogs_Action recreated with all security monitoring actions.';

GO

PRINT '04_AlterTables.sql complete.';
GO
