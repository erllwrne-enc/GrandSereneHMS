-- Backup_DB_HMS.sql
-- Makes a FULL backup of DB_HMS and checks the backup file right away.
-- The file goes to SQL Server's own default backup folder
-- (e.g. C:\Program Files\Microsoft SQL Server\MSSQL16.SQLEXPRESS\MSSQL\Backup).
--
-- Run it from SSMS (F5), or automatically every day with backup_hms.bat + Windows Task Scheduler.
-- Safe to run any time, even while the app is open.
-- Local SQL Server only: Azure SQL makes its own automatic backups (and does not allow BACKUP DATABASE).

USE [master];
GO

DECLARE @folder NVARCHAR(260) = CONVERT(NVARCHAR(260), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF RIGHT(@folder, 1) <> N'\' SET @folder = @folder + N'\';

DECLARE @file NVARCHAR(400) = @folder + N'DB_HMS_' + FORMAT(GETDATE(), 'yyyyMMdd_HHmmss') + N'.bak';

-- CHECKSUM makes SQL Server check every page while it writes the backup
BACKUP DATABASE [DB_HMS]
    TO DISK = @file
    WITH INIT, CHECKSUM, STATS = 25, NAME = N'DB_HMS full backup';

-- Proves the file is readable and complete (a backup you never checked is only a hope)
RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;

PRINT 'Backup saved and verified: ' + @file;
GO
