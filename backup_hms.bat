@echo off
rem ---------------------------------------------------------------------
rem backup_hms.bat  -  automatic daily backup of DB_HMS
rem
rem 1. Put this file and Backup_DB_HMS.sql in the SAME folder, e.g. C:\HMS_Backup_Tool
rem 2. Change the server name below if yours is not .\SQLEXPRESS
rem 3. Windows Task Scheduler -> Create Basic Task -> Daily (e.g. 6:00 PM)
rem        Action: Start a program -> this .bat file      Start in: this folder
rem 4. Test it once by double-clicking it. Backups appear in SQL Server's Backup folder.
rem (SQL Server Express has no built-in scheduler, so Windows does the scheduling.)
rem ---------------------------------------------------------------------
sqlcmd -S .\SQLEXPRESS -E -b -i "%~dp0Backup_DB_HMS.sql"
if errorlevel 1 (
    echo BACKUP FAILED
    exit /b 1
)
echo Backup finished.
