namespace M36.AdvancedTsql.Support
{
    /// <summary>
    /// The plant database of this module, written in T-SQL. Read it: these are the tables every
    /// exercise works with, and the comments say what each seeded row is for.
    /// </summary>
    public static class Schema
    {
        public static readonly string[] All = { Drop, CreateTables, CreateTypes, Seed };

        // A system-versioned (temporal) table cannot simply be dropped: versioning is switched off
        // first. EXEC(...) is used so that the ALTER is only compiled when the table exists.
        public const string Drop = @"
IF OBJECT_ID(N'dbo.Recipes') IS NOT NULL
BEGIN
    EXEC(N'ALTER TABLE dbo.Recipes SET (SYSTEM_VERSIONING = OFF)');
    DROP TABLE dbo.Recipes;
END;
DROP TABLE IF EXISTS dbo.RecipesHistory;
DROP TABLE IF EXISTS dbo.MachineSettings;
DROP TABLE IF EXISTS dbo.StateChanges;
DROP TABLE IF EXISTS dbo.CounterSamples;
DROP TABLE IF EXISTS dbo.Readings;
DROP TABLE IF EXISTS dbo.Equipment;
DROP TYPE IF EXISTS dbo.SettingList;
";

        public const string CreateTables = @"
-- The equipment hierarchy (ISA-95 style): site > area > line > machine. A tree in one table:
-- every row points at its parent. Exercise 4.
CREATE TABLE dbo.Equipment
(
    Id       int           NOT NULL PRIMARY KEY,
    ParentId int           NULL REFERENCES dbo.Equipment (Id),
    Name     nvarchar(50)  NOT NULL,
    Level    nvarchar(20)  NOT NULL        -- Site, Area, Line or Machine
);

-- Temperature readings. Exercises 1 and 8.
CREATE TABLE dbo.Readings
(
    Id          bigint IDENTITY(1,1) PRIMARY KEY,
    MachineId   int           NOT NULL REFERENCES dbo.Equipment (Id),
    ReadAt      datetime2(0)  NOT NULL,
    Temperature decimal(5,1)  NOT NULL
);

-- An absolute part counter, sampled from the PLC every 15 minutes. Exercise 2.
CREATE TABLE dbo.CounterSamples
(
    MachineId int          NOT NULL REFERENCES dbo.Equipment (Id),
    SampledAt datetime2(0) NOT NULL,
    Value     int          NOT NULL,
    PRIMARY KEY (MachineId, SampledAt)
);

-- One row each time a machine changes state. A state lasts until the next row. Exercise 3.
CREATE TABLE dbo.StateChanges
(
    MachineId int          NOT NULL REFERENCES dbo.Equipment (Id),
    ChangedAt datetime2(0) NOT NULL,
    State     nvarchar(20) NOT NULL,       -- Running, Stopped or Fault
    PRIMARY KEY (MachineId, ChangedAt)
);

-- Named settings per machine. Exercise 5.
CREATE TABLE dbo.MachineSettings
(
    MachineId int           NOT NULL REFERENCES dbo.Equipment (Id),
    Name      nvarchar(50)  NOT NULL,
    Value     nvarchar(100) NOT NULL,
    PRIMARY KEY (MachineId, Name)
);

-- Recipes, with every old version kept automatically by SQL Server (a temporal table).
-- ValidFrom and ValidTo are filled in by the server, in UTC. Exercise 6.
CREATE TABLE dbo.Recipes
(
    Id         int          NOT NULL PRIMARY KEY,
    Name       nvarchar(50) NOT NULL,
    TargetTemp decimal(5,1) NOT NULL,
    MixSeconds int          NOT NULL,
    ChangedBy  nvarchar(50) NOT NULL,
    ValidFrom  datetime2(3) GENERATED ALWAYS AS ROW START NOT NULL,
    ValidTo    datetime2(3) GENERATED ALWAYS AS ROW END   NOT NULL,
    PERIOD FOR SYSTEM_TIME (ValidFrom, ValidTo)
)
WITH (SYSTEM_VERSIONING = ON (HISTORY_TABLE = dbo.RecipesHistory));
";

        // A table type: the shape of a list that C# can send as ONE parameter. Exercise 5.
        public const string CreateTypes = @"
CREATE TYPE dbo.SettingList AS TABLE
(
    Name  nvarchar(50)  NOT NULL PRIMARY KEY,
    Value nvarchar(100) NOT NULL
);
";

        public const string Seed = @"
INSERT INTO dbo.Equipment (Id, ParentId, Name, Level) VALUES
    (1,  NULL, N'Plant',      N'Site'),
    (2,  1,    N'Packaging',  N'Area'),
    (3,  1,    N'Processing', N'Area'),
    (4,  2,    N'Line 1',     N'Line'),
    (5,  2,    N'Line 2',     N'Line'),
    (6,  4,    N'Filler 1',   N'Machine'),
    (7,  4,    N'Capper 1',   N'Machine'),
    (8,  5,    N'Filler 2',   N'Machine'),
    (9,  3,    N'Mixer',      N'Machine'),
    (10, 3,    N'Oven',       N'Machine');    -- the oven has never sent a reading

INSERT INTO dbo.Readings (MachineId, ReadAt, Temperature) VALUES
    (6, '2026-03-01T22:00:00', 70.0),         -- Id 1   the day before
    (6, '2026-03-01T23:00:00', 70.5),         -- Id 2
    (6, '2026-03-02T06:00:00', 71.0),         -- Id 3
    (6, '2026-03-02T06:01:00', 72.5),         -- Id 4
    (6, '2026-03-02T06:02:00', 73.0),         -- Id 5   two readings with the SAME latest time:
    (6, '2026-03-02T06:02:00', 73.4),         -- Id 6   the higher Id is the newer one
    (7, '2026-03-02T06:00:00', 40.0),         -- Id 7
    (7, '2026-03-02T06:05:00', 41.2),         -- Id 8
    (8, '2026-03-02T05:58:00', 69.9),         -- Id 9
    (9, '2026-03-02T06:03:00', 55.0);         -- Id 10

INSERT INTO dbo.CounterSamples (MachineId, SampledAt, Value) VALUES
    (6, '2026-03-02T06:00:00', 1000),
    (6, '2026-03-02T06:15:00', 1120),         -- +120
    (6, '2026-03-02T06:30:00', 1250),         -- +130
    (6, '2026-03-02T06:45:00',   30),         -- the PLC restarted and counted from 0: +30
    (6, '2026-03-02T07:00:00',  180),         -- +150
    (8, '2026-03-02T06:00:00',  500),
    (8, '2026-03-02T06:15:00',  560);

INSERT INTO dbo.StateChanges (MachineId, ChangedAt, State) VALUES
    (6,  '2026-03-02T05:30:00', N'Running'),
    (6,  '2026-03-02T06:20:00', N'Stopped'),  -- 15 minutes
    (6,  '2026-03-02T06:35:00', N'Running'),
    (6,  '2026-03-02T07:40:00', N'Fault'),    -- still in fault at 08:00
    (7,  '2026-03-02T05:50:00', N'Stopped'),  -- already stopped when the 06:00 shift starts
    (7,  '2026-03-02T06:10:00', N'Running'),
    (7,  '2026-03-02T07:00:00', N'Stopped'),  -- 5 minutes
    (7,  '2026-03-02T07:05:00', N'Running'),
    (7,  '2026-03-02T07:30:00', N'Stopped'),  -- 1 minute
    (7,  '2026-03-02T07:31:00', N'Running'),
    (8,  '2026-03-02T06:00:00', N'Running'),
    (9,  '2026-03-02T05:00:00', N'Running'),
    (9,  '2026-03-02T08:30:00', N'Stopped'),  -- after the shift
    (10, '2026-03-02T04:00:00', N'Stopped'),  -- before the shift, ended at 05:00
    (10, '2026-03-02T05:00:00', N'Running');

INSERT INTO dbo.MachineSettings (MachineId, Name, Value) VALUES
    (6, N'Speed',       N'120'),
    (6, N'Temperature', N'72'),
    (7, N'Speed',       N'90');

INSERT INTO dbo.Recipes (Id, Name, TargetTemp, MixSeconds, ChangedBy) VALUES
    (1, N'Tomato soup', 85.0, 600, N'seed');
";
    }
}
