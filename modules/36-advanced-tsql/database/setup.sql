-- Module 36: creates the course database, once. Then run seed.sql for the tables and rows.
--   .\course db 36            setup.sql, then seed.sql, on LocalDB (or COURSE_SQLSERVER)
-- Or open this file in SSMS, connect to (localdb)\MSSQLLocalDB, and press F5.
-- The tests do the same themselves; this is for exploring the data in SSMS before or after.

USE [master];
GO

IF DB_ID(N'CSharpCourse_M36') IS NULL
    CREATE DATABASE [CSharpCourse_M36];
GO
