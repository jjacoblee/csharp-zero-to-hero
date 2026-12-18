-- Module 37: the tables and their starting rows. Generated from Support/Schema.cs, which the
-- tests use; a test checks that the two stay the same. Run it again at any time to put the data
-- back to the start:   .\course db 37 seed      (or open it in SSMS and press F5)
-- Run setup.sql first, once, to create the database.

USE [CSharpCourse_M37];
GO

IF OBJECT_ID(N'dbo.Readings') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.partitions
                   WHERE object_id = OBJECT_ID(N'dbo.Readings') AND index_id = 1 AND rows = 200000)
    DROP TABLE dbo.Readings;

IF OBJECT_ID(N'dbo.Readings') IS NULL
BEGIN
    CREATE TABLE dbo.Readings
    (
        Id          int           NOT NULL PRIMARY KEY CLUSTERED,
        MachineId   int           NOT NULL,
        ReadAt      datetime2(0)  NOT NULL,
        Temperature decimal(5,1)  NOT NULL,
        Status      varchar(10)   NOT NULL,     -- varchar, not nvarchar: exercise 2
        Note        nvarchar(100) NOT NULL
    );

    WITH n AS
    (
        SELECT TOP (200000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
        FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b
    )
    INSERT INTO dbo.Readings WITH (TABLOCK) (Id, MachineId, ReadAt, Temperature, Status, Note)
    SELECT i,
           i % 20 + 1,
           DATEADD(SECOND, i * 15, '2026-01-01T00:00:00'),
           60 + (i % 200) / 10.0,
           CASE WHEN i % 50 = 0 THEN 'ALARM' ELSE 'OK' END,
           N'reading number ' + CAST(i AS nvarchar(10))
    FROM n;
END;
GO

DECLARE @sql nvarchar(max) = N'';
SELECT @sql = @sql + N'DROP INDEX ' + QUOTENAME(name) + N' ON dbo.Readings; '
FROM sys.indexes
WHERE object_id = OBJECT_ID(N'dbo.Readings') AND type = 2;    -- 2 = nonclustered
EXEC sys.sp_executesql @sql;
GO

DROP TABLE IF EXISTS dbo.LineTotals;
DROP TABLE IF EXISTS dbo.Bins;
DROP TABLE IF EXISTS dbo.OldEvents;

-- Good parts per line, updated all day by the line controllers. Exercise 5.
CREATE TABLE dbo.LineTotals
(
    LineId int NOT NULL PRIMARY KEY,
    Good   int NOT NULL
);

-- Storage bins. Stock moves between them. Exercise 6.
CREATE TABLE dbo.Bins
(
    Id  int NOT NULL PRIMARY KEY,
    Qty int NOT NULL CONSTRAINT CK_Bins_Qty CHECK (Qty >= 0)
);

-- An event log that must be trimmed. Exercise 7.
CREATE TABLE dbo.OldEvents
(
    Id   int IDENTITY(1,1) PRIMARY KEY,
    At   datetime2(0)  NOT NULL,
    Text nvarchar(100) NOT NULL
);
CREATE INDEX IX_OldEvents_At ON dbo.OldEvents (At);
GO

INSERT INTO dbo.LineTotals (LineId, Good) VALUES (1, 100), (2, 200);

INSERT INTO dbo.Bins (Id, Qty) VALUES (1, 1000), (2, 1000), (3, 5);

-- 12,000 events from 2025 (to be purged) and 500 from 2026 (to be kept).
WITH n AS
(
    SELECT TOP (12500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
    FROM sys.all_columns AS a CROSS JOIN sys.all_columns AS b
)
INSERT INTO dbo.OldEvents (At, Text)
SELECT CASE WHEN i <= 12000 THEN DATEADD(MINUTE, i, '2025-01-01T00:00:00')
            ELSE DATEADD(MINUTE, i, '2026-01-01T00:00:00') END,
       N'event ' + CAST(i AS nvarchar(10))
FROM n;
GO
