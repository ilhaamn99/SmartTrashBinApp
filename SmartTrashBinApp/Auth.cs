using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public enum UserRole
    {
        Admin,
        Operator
    }

    // Daftar hak akses (izin) yang ada di aplikasi
    public enum Izin
    {
        LihatMonitoring,
        JalankanSimulasi,
        HapusRiwayat,
        KelolaData,     // menu Data Tempat Sampah (CRUD)
        LihatLaporan
    }

    public static class Auth
    {
        // Pembagian hak akses per peran.
        private static readonly Dictionary<UserRole, HashSet<Izin>> hakAkses =
            new Dictionary<UserRole, HashSet<Izin>>
            {
                {
                    UserRole.Admin,
                    new HashSet<Izin>
                    {
                        Izin.LihatMonitoring,
                        Izin.JalankanSimulasi,
                        Izin.HapusRiwayat,
                        Izin.KelolaData,
                        Izin.LihatLaporan
                    }
                },
                {
                    UserRole.Operator,
                    new HashSet<Izin>
                    {
                        Izin.LihatMonitoring,
                        Izin.JalankanSimulasi,
                        Izin.LihatLaporan
                    }
                }
            };

        // METODE LOGIN YANG DIHUBUNGKAN KE STORED PROCEDURE SQL SERVER
        public static bool Login(string username, string password, out UserRole peran)
        {
            string errorDatabase;
            bool ok = Login(username, password, out peran, out errorDatabase);
            if (!string.IsNullOrEmpty(errorDatabase))
            {
                MessageBox.Show("Terjadi kesalahan koneksi database: " + errorDatabase,
                    "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return ok;
        }

        public static bool Login(string username, string password, out UserRole peran, out string errorDatabase)
        {
            peran = UserRole.Operator; // default
            errorDatabase = null;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return false;

            string userTrim = username.Trim();
            if (userTrim.Length > 50)
                userTrim = userTrim.Substring(0, 50);

            try
            {
                using (SqlConnection conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_LoginUser", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = userTrim;
                        cmd.Parameters.Add("@Password", SqlDbType.VarChar, 100).Value = password;

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string roleStr = reader["Role"] != DBNull.Value
                                    ? (Convert.ToString(reader["Role"]) ?? "")
                                    : "";
                                peran = roleStr.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                                    ? UserRole.Admin
                                    : UserRole.Operator;

                                reader.Close(); // Tutup reader sebelum menjalankan command lain pada koneksi yang sama

                                // CATAT LOGIN BERHASIL KE DATABASE
                                CatatRiwayatLogin(conn, userTrim, peran.ToString(), "BERHASIL");

                                return true;
                            }
                        }
                    }

                    // Jika gagal ditemukan (salah password/username), catat juga sebagai gagal (opsional)
                    CatatRiwayatLogin(conn, userTrim, "Unknown", "GAGAL");
                }
            }
            catch (Exception ex)
            {
                errorDatabase = ex.Message;
            }

            return false;
        }

        // Helper untuk memanggil sp_InsertLoginHistory
        private static void CatatRiwayatLogin(SqlConnection conn, string username, string role, string status)
        {
            try
            {
                using (SqlCommand cmdLog = new SqlCommand("sp_InsertLoginHistory", conn))
                {
                    cmdLog.CommandType = CommandType.StoredProcedure;
                    cmdLog.Parameters.AddWithValue("@Username", username);
                    cmdLog.Parameters.AddWithValue("@Role", role);
                    cmdLog.Parameters.AddWithValue("@StatusLogin", status);
                    cmdLog.ExecuteNonQuery();
                }
            }
            catch { /* Abaikan jika log gagal agar tidak mengganggu proses utama */ }
        }

        public static bool Bisa(UserRole peran, Izin izin)
        {
            HashSet<Izin> izinPeran;
            return hakAkses.TryGetValue(peran, out izinPeran) && izinPeran.Contains(izin);
        }

        public static string NamaPeran(UserRole peran)
        {
            return peran == UserRole.Admin ? "Administrator" : "Operator";
        }
    }
}