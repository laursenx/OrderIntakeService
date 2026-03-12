-- Order Intake Service - schema + seed data
-- SQL Server / LocalDB style script

IF OBJECT_ID('dbo.OrderLines', 'U') IS NOT NULL DROP TABLE dbo.OrderLines;
IF OBJECT_ID('dbo.Orders', 'U')     IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.Products', 'U')   IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID('dbo.Customers', 'U')  IS NOT NULL DROP TABLE dbo.Customers;
GO

-- ============================================================
-- Schema
-- ============================================================

CREATE TABLE dbo.Customers
(
    Id      INT           NOT NULL PRIMARY KEY IDENTITY(1,1),
    Name    NVARCHAR(100) NOT NULL,
    Email   NVARCHAR(200) NOT NULL,
    Phone   NVARCHAR(20)  NULL
);
GO

CREATE TABLE dbo.Products
(
    Id      INT           NOT NULL PRIMARY KEY IDENTITY(1,1),
    Name    NVARCHAR(100) NOT NULL,
    Price   DECIMAL(10,2) NOT NULL CONSTRAINT CK_Products_PositivePrice CHECK (Price >= 0)
);
GO

CREATE TABLE dbo.Orders
(
    Id          INT       NOT NULL PRIMARY KEY IDENTITY(1,1),
    CustomerId  INT       NOT NULL,
    Status      INT       NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (0),  -- 0=Draft, 1=Confirmed, 2=Cancelled
    CreatedAt   DATETIME2 NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (GETUTCDATE()),
    CONSTRAINT FK_Orders_Customer FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(Id)
);
GO

CREATE TABLE dbo.OrderLines
(
    Id         INT           NOT NULL PRIMARY KEY IDENTITY(1,1),
    OrderId    INT           NOT NULL,
    ProductId  INT           NOT NULL,
    Quantity   INT           NOT NULL,
    UnitPrice  DECIMAL(10,2) NOT NULL,  -- historical snapshot of product price
    CONSTRAINT FK_OrderLines_Order   FOREIGN KEY (OrderId)   REFERENCES dbo.Orders(Id),
    CONSTRAINT FK_OrderLines_Product FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
    CONSTRAINT CK_OrderLines_PositiveQuantity CHECK (Quantity > 0)
);
GO

CREATE INDEX IX_Orders_CustomerId     ON dbo.Orders(CustomerId);
CREATE INDEX IX_OrderLines_OrderId    ON dbo.OrderLines(OrderId);
GO

-- ============================================================
-- Seed data - Customers
-- ============================================================

SET IDENTITY_INSERT dbo.Customers ON;
INSERT INTO dbo.Customers (Id, Name, Email, Phone)
VALUES
    (1, 'Anna Jensen',   'anna.jensen@example.com',  '40 11 22 33'),
    (2, 'Bo Nielsen',    'bo.nielsen@example.com',   '40 22 33 44'),
    (3, 'Clara Hansen',  'clara.hansen@example.com', '40 33 44 55');
SET IDENTITY_INSERT dbo.Customers OFF;
GO

-- ============================================================
-- Seed data - Products
-- ============================================================

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (Id, Name, Price)
VALUES
    (1, 'Laptop Stand',        299.00),
    (2, 'USB-C Dock',          899.00),
    (3, 'Mechanical Keyboard', 749.00),
    (4, 'Wireless Mouse',      349.00),
    (5, '27" Monitor',        1899.00);
SET IDENTITY_INSERT dbo.Products OFF;
GO

-- ============================================================
-- Seed data - Orders
-- Anna Jensen: Draft order with two products
-- Bo Nielsen:  Confirmed order (cannot be modified)
-- Clara Hansen: Empty Draft order (cannot be confirmed)
-- ============================================================

SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (Id, CustomerId, Status, CreatedAt)
VALUES
    (1, 1, 0, '2026-03-01T09:00:00'),  -- Anna: Draft
    (2, 2, 1, '2026-02-20T14:30:00'),  -- Bo: Confirmed
    (3, 3, 0, '2026-03-05T11:00:00');  -- Clara: Empty Draft
SET IDENTITY_INSERT dbo.Orders OFF;
GO

-- ============================================================
-- Seed data - Order lines
-- Anna's draft order has Laptop Stand + USB-C Dock
-- Bo's confirmed order has Mechanical Keyboard (at historic price 749.00)
-- Clara's order has no lines (for testing empty confirm rejection)
-- ============================================================

SET IDENTITY_INSERT dbo.OrderLines ON;
INSERT INTO dbo.OrderLines (Id, OrderId, ProductId, Quantity, UnitPrice)
VALUES
    (1, 1, 1, 2, 299.00),   -- Anna: 2x Laptop Stand @ 299.00
    (2, 1, 2, 1, 899.00),   -- Anna: 1x USB-C Dock @ 899.00
    (3, 2, 3, 1, 749.00);   -- Bo: 1x Mechanical Keyboard @ 749.00 (historic price)
SET IDENTITY_INSERT dbo.OrderLines OFF;
GO

-- Helpful queries for quick manual checks

SELECT * FROM dbo.Customers  ORDER BY Id;
SELECT * FROM dbo.Products   ORDER BY Id;
SELECT * FROM dbo.Orders     ORDER BY Id;
SELECT * FROM dbo.OrderLines ORDER BY OrderId, Id;
GO
