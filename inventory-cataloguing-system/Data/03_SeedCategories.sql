-- FILE        : 03_SeedCategories.sql
-- PROJECT     : Secure Client–Server Application
-- PROGRAMMERS : Cy Iver Torrefranca, Tuan Thanh Nguyen, Ritik Sanjiv Vyas
-- DESCRIPTION :
--   Third script to run. Inserts the 8 categories of items into the Categories table,
--   only if they do not already exist.
--   Making sure that can be run multiple times without creating duplicates allows us to re-run it if we need to.

USE InventoryCataloguing;
GO

-- Insert only rows that do not already exist (idempotent seed)
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Electronics')
    INSERT INTO Categories (Name, Description)
    VALUES ('Electronics', 'TVs, computers, phones, appliances');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Furniture')
    INSERT INTO Categories (Name, Description)
    VALUES ('Furniture', 'Sofas, beds, desks, chairs');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Jewellery and Art')
    INSERT INTO Categories (Name, Description)
    VALUES ('Jewellery and Art', 'Watches, paintings, collectibles');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Clothing')
    INSERT INTO Categories (Name, Description)
    VALUES ('Clothing', 'Apparel, footwear, accessories');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Tools and Equipment')
    INSERT INTO Categories (Name, Description)
    VALUES ('Tools and Equipment', 'Power tools, garden equipment');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Sports and Leisure')
    INSERT INTO Categories (Name, Description)
    VALUES ('Sports and Leisure', 'Bicycles, gym equipment, instruments');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Documents')
    INSERT INTO Categories (Name, Description)
    VALUES ('Documents', 'Passports, titles, certifications');

IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Other')
    INSERT INTO Categories (Name, Description)
    VALUES ('Other', 'Everything else');

GO

-- Verify the seed data
SELECT CategoryId, Name, Description FROM Categories ORDER BY CategoryId;
GO

PRINT '03_SeedCategories.sql complete.';
GO
