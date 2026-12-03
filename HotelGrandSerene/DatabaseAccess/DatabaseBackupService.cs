// One click = a full, checked backup of the database (used by the Super Admin tab's
// "Back Up Database" button). Same job as Backup_DB_HMS.sql.
//
// Works with a LOCAL SQL Server, where the app's Windows account may run BACKUP.
// On Azure SQL the BACKUP command is not allowed (Azure keeps automatic backups instead).

using System;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace GrandSereneHotel.DatabaseAccess
{
    public static class DatabaseBackupService
    {
        // Returns null on success (filePath = the .bak that was written), otherwise a message.
        public static string BackupNow(out string filePath)
        {
            filePath = "";
            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string dbName = conn.Database;                         // "DB_HMS"
                    string quoted = "[" + dbName.Replace("]", "]]") + "]";

                    // SQL Server's own backup folder (it always has permission to write there)
                    string folder;
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT CONVERT(NVARCHAR(260), SERVERPROPERTY('InstanceDefaultBackupPath'))", conn))
                    {
                        object o = cmd.ExecuteScalar();
                        folder = (o == null || o == DBNull.Value) ? "" : o.ToString();
                    }
                    if (folder == "")
                        return "SQL Server did not report a backup folder. Run Backup_DB_HMS.sql from SSMS instead.";
                    if (!folder.EndsWith("\\")) folder += "\\";

                    string file = folder + dbName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".bak";

                    using (SqlCommand cmd = new SqlCommand(
                        "BACKUP DATABASE " + quoted + " TO DISK = @File WITH INIT, CHECKSUM, NAME = N'DB_HMS full backup'", conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@File", file);
                        cmd.ExecuteNonQuery();
                    }

                    // Prove the file is complete and readable
                    using (SqlCommand cmd = new SqlCommand(
                        "RESTORE VERIFYONLY FROM DISK = @File WITH CHECKSUM", conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.Parameters.AddWithValue("@File", file);
                        cmd.ExecuteNonQuery();
                    }

                    filePath = file;
                    return null;
                }
            }
            catch (Exception ex)
            {
                filePath = "";
                return "The backup failed:\n\n" + ex.Message;
            }
        }
    }
}