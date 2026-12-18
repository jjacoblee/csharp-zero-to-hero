-- Module 37: creates the course database, once. Then run seed.sql for the tables and rows.
--   .\course db 37            setup.sql, then seed.sql, on LocalDB (or COURSE_SQLSERVER)
-- Or open this file in SSMS, connect to (localdb)\MSSQLLocalDB, and press F5.

USE [master];
GO

-- The collation is fixed so that exercise 2 behaves the same on every server: with a SQL_
-- collation, an nvarchar parameter against a varchar column cannot seek.
IF DB_ID(N'CSharpCourse_M37') IS NULL
    CREATE DATABASE [CSharpCourse_M37] COLLATE SQL_Latin1_General_CP1_CI_AS;
GO

-- Exercise 5 reads with snapshot isolation, which is off by default.
ALTER DATABASE [CSharpCourse_M37] SET ALLOW_SNAPSHOT_ISOLATION ON;
GO
