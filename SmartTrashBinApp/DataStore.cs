using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace SmartTrashBinApp
{
    // Model data sesuai standar profesional
    public class TempatSampah
    {
        public int BinID;
        public string Kode;
        public string NamaLokasi;
        public int TinggiCm;
        public int Status; // 1 = Aktif, 0 = Nonaktif
        public bool IsDeleted;
        public string CreatedBy;
        public DateTime CreatedDate;
        public string LastUpdatedBy;
        public DateTime LastUpdatedDate;

        public bool Aktif { get { return Status == 1 && !IsDeleted; } }
    }

    public class Pembacaan
    {
        public DateTime Waktu;
        public string KodeTong;
        public int JarakCm;
        public double Kapasitas;
        public string StatusText;   // NORMAL / HAMPIR PENUH / PENUH
        public bool Alarm;
    }

    public static class DataStore
    {
        // Mengambil daftar tempat sampah langsung dari Database SQL Server
        public static List<TempatSampah> Tong
        {
            get
            {
                List<TempatSampah> list = new List<TempatSampah>();
                try
                {
                    using (SqlConnection conn = DatabaseConnection.GetConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("sp_GetAllTrashBins", conn))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    list.Add(new TempatSampah
                                    {
                                        BinID = reader["BinID"] != DBNull.Value ? Convert.ToInt32(reader["BinID"]) : 0,
                                        Kode = reader["KodeBin"] != DBNull.Value ? reader["KodeBin"].ToString() : "",
                                        NamaLokasi = reader["NamaLokasi"] != DBNull.Value ? reader["NamaLokasi"].ToString() : "",
                                        TinggiCm = reader["TinggiTong"] != DBNull.Value ? Convert.ToInt32(reader["TinggiTong"]) : 40,
                                        Status = (reader["StatusBin"] != DBNull.Value && reader["StatusBin"].ToString() == "Aktif") ? 1 : 0,
                                        IsDeleted = false,
                                        CreatedBy = reader["DiubahOleh"] != DBNull.Value ? reader["DiubahOleh"].ToString() : "admin",
                                        CreatedDate = reader["TerakhirDiubah"] != DBNull.Value ? Convert.ToDateTime(reader["TerakhirDiubah"]) : DateTime.Now,
                                        LastUpdatedBy = reader["DiubahOleh"] != DBNull.Value ? reader["DiubahOleh"].ToString() : "admin",
                                        LastUpdatedDate = reader["TerakhirDiubah"] != DBNull.Value ? Convert.ToDateTime(reader["TerakhirDiubah"]) : DateTime.Now
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Windows.Forms.MessageBox.Show("Gagal memuat data tempat sampah dari database: " + ex.Message, "Error Database", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                }
                return list;
            }
        }

        // Mengambil riwayat pembacaan dari tabel MonitoringHistory
        public static List<Pembacaan> Riwayat
        {
            get
            {
                List<Pembacaan> list = new List<Pembacaan>();
                try
                {
                    using (SqlConnection conn = DatabaseConnection.GetConnection())
                    {
                        conn.Open();
                        // Nama kolom PERSIS seperti tabel MonitoringHistory versi baru
                        string query = "SELECT Waktu, JarakSensor, Kapasitas, Status, Alarm FROM MonitoringHistory ORDER BY Waktu DESC";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    Pembacaan p = new Pembacaan();
                                    p.Waktu = Convert.ToDateTime(reader["Waktu"]);
                                    // "12 cm" -> 12
                                    p.JarakCm = (int)Math.Round(ParseAngka(reader["JarakSensor"].ToString()));
                                    // "70.0%" -> 70.0
                                    p.Kapasitas = ParseAngka(reader["Kapasitas"].ToString());
                                    // Status sudah teks (NORMAL / HAMPIR PENUH / PENUH) -> tampilkan apa adanya
                                    p.StatusText = reader["Status"].ToString();
                                    // "AKTIF" -> true, selain itu false
                                    string alarmTeks = reader["Alarm"].ToString().Trim().ToUpper();
                                    p.Alarm = (alarmTeks == "AKTIF" || alarmTeks == "YA" || alarmTeks == "TRUE" || alarmTeks == "ON" || alarmTeks == "1");
                                    // Tabel MonitoringHistory tidak menyimpan kode tong, isi "-" supaya tampilan tetap jalan
                                    p.KodeTong = "-";
                                    list.Add(p);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Windows.Forms.MessageBox.Show("Gagal memuat riwayat monitoring: " + ex.Message, "Error Database", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                }
                return list;
            }
        }

        // Helper: mengambil angka dari teks seperti "12 cm" atau "70.0%"
        private static double ParseAngka(string teks)
        {
            if (string.IsNullOrWhiteSpace(teks)) return 0;

            string angka = "";
            foreach (char c in teks)
            {
                if (char.IsDigit(c) || c == '.' || c == ',')
                    angka += c;
                else if (angka.Length > 0)
                    break; // ketemu huruf ('c' dari "cm" atau '%') -> berhenti
            }

            double nilai;
            double.TryParse(angka.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out nilai);
            return nilai;
        }

        public static string BuatKode()
        {
            int maks = 0;
            foreach (TempatSampah t in Tong)
            {
                int angka;
                if (t.Kode.StartsWith("TS-") && int.TryParse(t.Kode.Substring(3), out angka) && angka > maks)
                    maks = angka;
            }
            return "TS-" + (maks + 1).ToString("000");
        }

        public static bool NamaTerpakai(string nama, string kodeAbaikan)
        {
            foreach (TempatSampah t in Tong)
            {
                if (t.IsDeleted || t.Kode == kodeAbaikan) continue;
                if (string.Equals(t.NamaLokasi, nama, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static string NamaDari(string kode)
        {
            foreach (TempatSampah t in Tong)
                if (t.Kode == kode) return t.NamaLokasi;
            return kode;
        }

        public static Pembacaan Terakhir(string kode)
        {
            // MonitoringHistory tidak menyimpan KodeTong,
            // jadi kembalikan pembacaan terbaru (baris pertama, sudah ORDER BY Waktu DESC)
            List<Pembacaan> semua = Riwayat;
            if (semua.Count > 0) return semua[0];
            return null;
        }

        // ===================================================
        // CRUD DATABASE (STORED PROCEDURE)
        // ===================================================
        public static void Tambah(string kode, string namaLokasi, int tinggiCm, int status, string user)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("sp_InsertTrashBin", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@KodeBin", kode);
                    cmd.Parameters.AddWithValue("@NamaLokasi", namaLokasi);
                    cmd.Parameters.AddWithValue("@TinggiTong", tinggiCm);
                    cmd.Parameters.AddWithValue("@StatusBin", status == 1 ? "Aktif" : "Nonaktif");
                    cmd.Parameters.AddWithValue("@DiubahOleh", user);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void Ubah(int binId, string kode, string namaLokasi, int tinggiCm, int status, string user)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("sp_UpdateTrashBin", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BinID", binId);
                    cmd.Parameters.AddWithValue("@KodeBin", kode);
                    cmd.Parameters.AddWithValue("@NamaLokasi", namaLokasi);
                    cmd.Parameters.AddWithValue("@TinggiTong", tinggiCm);
                    cmd.Parameters.AddWithValue("@StatusBin", status == 1 ? "Aktif" : "Nonaktif");
                    cmd.Parameters.AddWithValue("@DiubahOleh", user);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void Hapus(int binId, string user)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("sp_DeleteTrashBin", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BinID", binId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}