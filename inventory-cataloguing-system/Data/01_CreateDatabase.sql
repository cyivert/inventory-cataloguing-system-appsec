-- FILE        : 01_CreateDatabase.sql
-- PROJECT     : Secure Client–Server Application
-- PROGRAMMERS : Cy Iver Torrefranca, Tuan Thanh Nguyen, Ritik Sanjiv Vyas
-- DESCRIPTION :
--   First script to run. Creates the InventoryCataloguing database
--   if it does not already exist.
--   Execute this in SSMS connected to your SQL Server instance
--   (NOT localDB) before running any other scripts.


USE master;
GO

-- Only create the database if it does not already exist
IF NOT EXISTS (
    SELECT name FROM sys.databases WHERE name = N'InventoryCataloguing'
)
BEGIN
    CREATE DATABASE InventoryCataloguing;
    PRINT 'Database InventoryCataloguing created.';
END
ELSE
BEGIN
    PRINT 'Database InventoryCataloguing already exists — skipped.';
END
GO
