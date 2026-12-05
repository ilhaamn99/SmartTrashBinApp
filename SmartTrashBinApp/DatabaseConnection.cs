using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    internal class DatabaseConnection
    {
        // Tanda titik (.) otomatis menyesuaikan ke nama laptop lokal (HYPEG12 maupun LAPTOP-L790V786)
        private static string connectionString = @"Server=.\SQLSERVER2016;Database=SmartTrashBinDB;Integrated Security=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}