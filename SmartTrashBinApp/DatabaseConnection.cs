using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    internal class DatabaseConnection
    {
        // Baca dari App.config, fallback ke default jika tidak ada
        private static string GetConnectionString()
        {
            try
            {
                // Coba baca dari App.config
                string connStr = ConfigurationManager.ConnectionStrings["SmartTrashBinDB"]?.ConnectionString;
                if (!string.IsNullOrWhiteSpace(connStr))
                    return connStr;
            }
            catch { }

            // Fallback: default connection string
            // Tanda titik (.) otomatis menyesuaikan ke nama laptop lokal
            return @"Server=.\SQLSERVER2016;Database=SmartTrashBinDB;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        private static readonly string connectionString = GetConnectionString();

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }

        public static string GetConnectionStringInfo()
        {
            return connectionString;
        }
    }
}