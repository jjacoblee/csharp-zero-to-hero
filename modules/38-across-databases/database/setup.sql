-- Module 38: creates the two course databases, once. Then run seed.sql for the tables and rows.
--   .\course db 38            setup.sql, then seed.sql, on LocalDB (or COURSE_SQLSERVER)
-- Or open this file in SSMS, connect to (localdb)\MSSQLLocalDB, and press F5.

USE [master];
GO

-- One plays the MES, the other the ERP. In a plant they are often on different servers.
IF DB_ID(N'CSharpCourse_M38_Mes') IS NULL
    CREATE DATABASE [CSharpCourse_M38_Mes];
GO

IF DB_ID(N'CSharpCourse_M38_Erp') IS NULL
    CREATE DATABASE [CSharpCourse_M38_Erp];
GO

-- Change tracking (exercise 3) should be read with snapshot isolation.
ALTER DATABASE [CSharpCourse_M38_Mes] SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.change_tracking_databases WHERE database_id = DB_ID(N'CSharpCourse_M38_Mes'))
    ALTER DATABASE [CSharpCourse_M38_Mes] SET CHANGE_TRACKING = ON (CHANGE_RETENTION = 2 DAYS, AUTO_CLEANUP = ON);
GO
