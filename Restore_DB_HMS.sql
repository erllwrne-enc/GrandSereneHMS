-- Restore_DB_HMS.sql
-- What to do when DB_HMS is damaged, or someone saved bad data. Run the parts ONE AT A TIME.
-- Close the Grand Serene app on every computer first.

USE [master];
GO

-- =====================================================================
-- PART 1: IS THE DATABASE REALLY DAMAGED?   (read-only, safe)
-- Result: no output / "0 errors" = healthy.  Any error text = damaged -> go to PART 2.
-- =====================================================================
DBCC CHECKDB (N'DB_HMS') WITH NO_INFOMSGS;
GO

-- =====================================================================
-- PART 2: FIND YOUR BACKUPS   (read-only, safe)
-- Shows the backups SQL Server has made, newest first. Copy the physical_device_name you want.
-- =====================================================================
SELECT TOP 10
       bs.backup_finish_date, bmf.physical_device_name
FROM msdb.dbo.backupset bs
JOIN msdb.dbo.backupmediafamily bmf ON bmf.media_set_id = bs.media_set_id
WHERE bs.database_name = N'DB_HMS' AND bs.type = 'D'
ORDER BY bs.backup_finish_date DESC;
GO

-- =====================================================================
-- PART 3: RESTORE   (this REPLACES the current DB_HMS with the backup)
-- 1) Paste the file path between the quotes below.   2) Select PART 3 only and Execute.
-- Everything saved AFTER that backup is lost - that is why we back up every day.
-- =====================================================================
DECLARE @bak NVARCHAR(400) = N'C:\PUT\THE\BACKUP\FILE\HERE.bak';

ALTER DATABASE [DB_HMS] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;   -- kicks everybody out
RESTORE DATABASE [DB_HMS] FROM DISK = @bak WITH REPLACE, CHECKSUM, STATS = 10;
ALTER DATABASE [DB_HMS] SET MULTI_USER;
GO

-- =====================================================================
-- PART 4: CHECK THE RESULT   (read-only, safe)
-- =====================================================================
USE [DB_HMS];
SELECT (SELECT COUNT(*) FROM EMPLOYEE)    AS Employees,
       (SELECT COUNT(*) FROM RESERVATION) AS Reservations,
       (SELECT COUNT(*) FROM PAYMENT)     AS Payments;
GO

-- =====================================================================
-- LAST RESORT: no usable backup at all.
-- The structure and sample data are scripted in the project's repository:
--   DB_HMS.sql  ->  seed_rooms.sql  ->  seed_admin.sql  ->  roles_fix.sql
-- That rebuilds an EMPTY, working system in a few minutes (the bookings and payments are gone).
-- =====================================================================
