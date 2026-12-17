namespace M38.AcrossDatabases.Support
{
    /// <summary>
    /// The two databases of this module, small enough to check by eye.
    ///
    /// MES (CSharpCourse_M38_Mes)
    ///   dbo.Orders      4 production orders. Change tracking is on: exercise 3 copies it to the ERP.
    ///   dbo.Production  30 production records, 10 a day on 1, 2 and 3 March 2026, 10 parts each.
    ///   dbo.Shipments   empty; exercise 2 writes to it.
    ///   dbo.ErpStock, dbo.ErpPostings   synonyms for the ERP's tables (exercise 1 makes them;
    ///                   the reset makes them too, so that exercise 2 works on its own).
    ///
    /// ERP (CSharpCourse_M38_Erp)
    ///   dbo.Stock       Bolt M8 100, Nut M8 40, Washer 0. Qty can never go below 0 (CHECK).
    ///   dbo.OrderCopy   empty; the ERP's copy of the MES orders (exercise 3). Qty must be above 0.
    ///   dbo.SyncState   empty; how far the copy has got.
    ///   dbo.Postings    the ERP's record of the same production, with three differences on purpose:
    ///                   production 15 (2 March) is missing, 27 (3 March) says 12 parts instead of
    ///                   10, and 31 (4 March) exists only here. Exercise 4 finds them.
    ///   dbo.ErpOrders   6,000 customer orders, Ids 1 to 6,000 (exercise 6).
    /// </summary>
    public static class Schema
    {
        public const string ResetErp = @"
DROP TABLE IF EXISTS dbo.Stock, dbo.OrderCopy, dbo.SyncState, dbo.Postings, dbo.ErpOrders;

CREATE TABLE dbo.Stock
(
    Product nvarchar(50) NOT NULL PRIMARY KEY,
    Qty     int          NOT NULL CONSTRAINT CK_Stock_Qty CHECK (Qty >= 0)
);
INSERT dbo.Stock (Product, Qty) VALUES (N'Bolt M8', 100), (N'Nut M8', 40), (N'Washer', 0);

CREATE TABLE dbo.OrderCopy
(
    Id      int          NOT NULL PRIMARY KEY,
    Product nvarchar(50) NOT NULL,
    Qty     int          NOT NULL CONSTRAINT CK_OrderCopy_Qty CHECK (Qty > 0),
    Status  varchar(20)  NOT NULL
);

CREATE TABLE dbo.SyncState
(
    Name        varchar(50) NOT NULL PRIMARY KEY,
    LastVersion bigint      NOT NULL
);

CREATE TABLE dbo.Postings
(
    ProductionId int          NOT NULL PRIMARY KEY,
    ProducedAt   datetime2(0) NOT NULL,
    Qty          int          NOT NULL
);

WITH n AS (SELECT TOP (30) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Id FROM sys.all_objects)
INSERT dbo.Postings (ProductionId, ProducedAt, Qty)
SELECT Id,
       DATEADD(HOUR, (Id - 1) % 10, DATEADD(DAY, (Id - 1) / 10, CAST('2026-03-01T06:00:00' AS datetime2(0)))),
       CASE WHEN Id = 27 THEN 12 ELSE 10 END
FROM n
WHERE Id <> 15;
INSERT dbo.Postings (ProductionId, ProducedAt, Qty) VALUES (31, '2026-03-04T06:00:00', 10);

CREATE TABLE dbo.ErpOrders
(
    Id       int          NOT NULL PRIMARY KEY,
    Customer nvarchar(50) NOT NULL,
    Qty      int          NOT NULL,
    DueDate  date         NOT NULL
);

WITH n AS (SELECT TOP (6000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Id
           FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT dbo.ErpOrders (Id, Customer, Qty, DueDate)
SELECT Id, N'Customer ' + CAST(Id % 50 AS nvarchar(10)), 100 + Id % 7, DATEADD(DAY, Id % 30, CAST('2026-04-01' AS date))
FROM n;";

        public const string ResetMes = @"
DROP SYNONYM IF EXISTS dbo.ErpStock;
DROP SYNONYM IF EXISTS dbo.ErpPostings;
DROP TABLE IF EXISTS dbo.Orders, dbo.Production, dbo.Shipments;

CREATE TABLE dbo.Orders
(
    Id      int          NOT NULL PRIMARY KEY,
    Product nvarchar(50) NOT NULL,
    Qty     int          NOT NULL,
    Status  varchar(20)  NOT NULL
);
ALTER TABLE dbo.Orders ENABLE CHANGE_TRACKING;
INSERT dbo.Orders (Id, Product, Qty, Status) VALUES
    (1, N'Bolt M8', 500, 'Released'),
    (2, N'Nut M8',  300, 'Released'),
    (3, N'Washer', 1000, 'Planned'),
    (4, N'Bracket',  50, 'Planned');

CREATE TABLE dbo.Production
(
    Id         int          NOT NULL PRIMARY KEY,
    OrderId    int          NOT NULL,
    ProducedAt datetime2(0) NOT NULL,
    Qty        int          NOT NULL
);

WITH n AS (SELECT TOP (30) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Id FROM sys.all_objects)
INSERT dbo.Production (Id, OrderId, ProducedAt, Qty)
SELECT Id, 1 + (Id - 1) % 3,
       DATEADD(HOUR, (Id - 1) % 10, DATEADD(DAY, (Id - 1) / 10, CAST('2026-03-01T06:00:00' AS datetime2(0)))),
       10
FROM n;

CREATE TABLE dbo.Shipments
(
    Id        int          NOT NULL IDENTITY PRIMARY KEY,
    OrderId   int          NOT NULL,
    Product   nvarchar(50) NOT NULL,
    Qty       int          NOT NULL,
    ShippedAt datetime2(0) NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE SYNONYM dbo.ErpStock FOR [" + SqlServerDb.ErpDatabase + @"].dbo.Stock;
CREATE SYNONYM dbo.ErpPostings FOR [" + SqlServerDb.ErpDatabase + @"].dbo.Postings;";
    }
}
