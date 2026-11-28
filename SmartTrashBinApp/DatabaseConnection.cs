using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    internal class DatabaseConnection
    {
        // String Koneksi ke SQL Server sesuai nama server laptopmu (HYPEG12\SQLSERVER2016) dan database kita
        private static string connectionString = @"Server=HYPEG12\SQLSERVER2016;Database=SmartTrashBinDB;Integrated Security=True;";

        // Fungsi untuk mengembalikan objek SqlConnection
        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}