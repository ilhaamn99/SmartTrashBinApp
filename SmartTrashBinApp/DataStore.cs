using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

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
        public int LogID;
        public int BinID;           // BARU: tempat sampah yang dibaca (0 = tidak ada)
        public DateTime Waktu;
        public string KodeTong;     // contoh: TS-001 (atau "-")
        public string NamaLokasi;   // BARU: contoh: Gerbang Utama (atau "-")
        public double JarakCm;      // desimal, contoh 12,5
        public double Kapasitas;
        public string StatusText;   // NORMAL / HAMPIR PENUH / PENUH
        public bool Alarm;
    }

    public static class DataStore
    {
        public const string CompanyCode = "STBIN";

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
                                    DateTime terakhirDiubah = reader["TerakhirDiubah"] != DBNull.Value
                                        ? Convert.ToDateTime(reader["TerakhirDiubah"])
                                        : DateTime.Now;
                                    string diubahOleh = reader["DiubahOleh"] != DBNull.Value
                                        ? Convert.ToString(reader["DiubahOleh"])
                                        : "admin";
                                    string createdBy = reader["CreatedBy"] != DBNull.Value
                                        ? Convert.ToString(reader["CreatedBy"])
                                        : diubahOleh;
                                    DateTime createdDate = reader["CreatedDate"] != DBNull.Value
                                        ? Convert.ToDateTime(reader["CreatedDate"])
                                        : terakhirDiubah;
                                    string statusBin = reader["StatusBin"] != DBNull.Value
                                        ? Convert.ToString(reader["StatusBin"])
                                        : "";

                                    list.Add(new TempatSampah
                                    {
                                        BinID = reader["BinID"] != DBNull.Value ? Convert.ToInt32(reader["BinID"]) : 0,
                                        Kode = reader["KodeBin"] != DBNull.Value ? Convert.ToString(reader["KodeBin"]) : "",
                                        NamaLokasi = reader["NamaLokasi"] != DBNull.Value ? Convert.ToString(reader["NamaLokasi"]) : "",
                                        TinggiCm = reader["TinggiTong"] != DBNull.Value ? Convert.ToInt32(reader["TinggiTong"]) : 40,
                                        Status = string.Equals(statusBin, "Aktif", StringComparison.OrdinalIgnoreCase) ? 1 : 0,
                                        IsDeleted = false,
                                        CreatedBy = createdBy ?? "admin",
                                        CreatedDate = createdDate,
                                        LastUpdatedBy = diubahOleh ?? "admin",
                                        LastUpdatedDate = terakhirDiubah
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

        // Mengambil riwayat pembacaan dari tabel MonitoringHistory (sudah JOIN ke TrashBins)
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
                        using (SqlCommand cmd = new SqlCommand("sp_GetAllMonitoring", conn))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    list.Add(MapPembacaan(reader));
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

        private static Pembacaan MapPembacaan(SqlDataReader reader)
        {
            Pembacaan p = new Pembacaan();
            p.LogID = reader["LogID"] != DBNull.Value ? Convert.ToInt32(reader["LogID"]) : 0;
            p.BinID = reader["BinID"] != DBNull.Value ? Convert.ToInt32(reader["BinID"]) : 0;
            p.KodeTong = reader["KodeBin"] != DBNull.Value ? Convert.ToString(reader["KodeBin"]) : "-";
            p.NamaLokasi = reader["NamaLokasi"] != DBNull.Value ? Convert.ToString(reader["NamaLokasi"]) : "-";
            p.Waktu = reader["Waktu"] != DBNull.Value ? Convert.ToDateTime(reader["Waktu"]) : DateTime.Now;
            p.JarakCm = reader["JarakSensor"] != DBNull.Value ? ParseAngka(Convert.ToString(reader["JarakSensor"])) : 0;
            p.Kapasitas = reader["Kapasitas"] != DBNull.Value ? ParseAngka(Convert.ToString(reader["Kapasitas"])) : 0;
            string status = reader["Status"] != DBNull.Value ? Convert.ToString(reader["Status"]) : "";
            p.StatusText = string.IsNullOrWhiteSpace(status) ? "NORMAL" : status.Trim();
            string alarmRaw = reader["Alarm"] != DBNull.Value ? (Convert.ToString(reader["Alarm"]) ?? "") : "";
            string alarmTeks = alarmRaw.Trim().ToUpperInvariant();
            p.Alarm = alarmTeks == "AKTIF" || alarmTeks == "YA" || alarmTeks == "TRUE" || alarmTeks == "ON" || alarmTeks == "1";
            return p;
        }

        // LAPORAN: memanggil sp_GetLaporanMonitoring (filter dilakukan di database)
        // binId <= 0 = semua lokasi, status kosong = semua status
        public static List<Pembacaan> LaporanMonitoring(DateTime dari, DateTime sampai, int binId, string status)
        {
            List<Pembacaan> list = new List<Pembacaan>();
            try
            {
                using (SqlConnection conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_GetLaporanMonitoring", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@Dari", SqlDbType.Date).Value = dari.Date;
                        cmd.Parameters.Add("@Sampai", SqlDbType.Date).Value = sampai.Date;
                        cmd.Parameters.Add("@BinID", SqlDbType.Int).Value = binId > 0 ? (object)binId : DBNull.Value;
                        cmd.Parameters.Add("@Status", SqlDbType.VarChar, 30).Value =
                            string.IsNullOrEmpty(status) ? (object)DBNull.Value : status;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read()) list.Add(MapPembacaan(reader));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show("Gagal memuat laporan: " + ex.Message, "Error Database",
                    System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
            }
            return list;
        }

        // Helper: mengambil angka dari teks seperti "12 cm", "12.5 cm" atau "70.0%"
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
            double.TryParse(angka.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out nilai);
            return nilai;
        }

        public static string BuatKode()
        {
            int maks = 0;
            foreach (TempatSampah t in Tong)
            {
                string kode = t.Kode ?? "";
                int angka;
                if (kode.StartsWith("TS-", StringComparison.OrdinalIgnoreCase) && int.TryParse(kode.Substring(3), out angka) && angka > maks)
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

        // Pembacaan terbaru milik satu tempat sampah (berdasarkan BinID)
        public static Pembacaan Terakhir(int binId)
        {
            foreach (Pembacaan p in Riwayat) // sudah ORDER BY Waktu DESC
                if (p.BinID == binId) return p;
            return null;
        }

        // Kompatibel dengan kode lama yang memanggil Terakhir(kode)
        public static Pembacaan Terakhir(string kode)
        {
            foreach (Pembacaan p in Riwayat)
                if (p.KodeTong == kode) return p;
            return null;
        }

        // Semua pembacaan milik satu tempat sampah (berguna untuk Laporan)
        public static List<Pembacaan> RiwayatBin(int binId)
        {
            return Riwayat.FindAll(p => p.BinID == binId);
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
                    cmd.Parameters.Add("@KodeBin", SqlDbType.VarChar, 20).Value = kode;
                    cmd.Parameters.Add("@NamaLokasi", SqlDbType.VarChar, 100).Value = namaLokasi;
                    cmd.Parameters.Add("@TinggiTong", SqlDbType.Int).Value = tinggiCm;
                    cmd.Parameters.Add("@StatusBin", SqlDbType.VarChar, 20).Value = status == 1 ? "Aktif" : "Nonaktif";
                    cmd.Parameters.Add("@DiubahOleh", SqlDbType.VarChar, 50).Value = user;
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
                    cmd.Parameters.Add("@BinID", SqlDbType.Int).Value = binId;
                    cmd.Parameters.Add("@KodeBin", SqlDbType.VarChar, 20).Value = kode;
                    cmd.Parameters.Add("@NamaLokasi", SqlDbType.VarChar, 100).Value = namaLokasi;
                    cmd.Parameters.Add("@TinggiTong", SqlDbType.Int).Value = tinggiCm;
                    cmd.Parameters.Add("@StatusBin", SqlDbType.VarChar, 20).Value = status == 1 ? "Aktif" : "Nonaktif";
                    cmd.Parameters.Add("@DiubahOleh", SqlDbType.VarChar, 50).Value = user;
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
                    cmd.Parameters.Add("@BinID", SqlDbType.Int).Value = binId;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void TambahRiwayat(string companyCode, int binId, DateTime waktu, double jarakCm, double kapasitas, string status, bool alarm, string createdBy)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("sp_InsertMonitoring", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@CompanyCode", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(companyCode) ? CompanyCode : companyCode;
                    cmd.Parameters.Add("@BinID", SqlDbType.Int).Value = binId > 0 ? (object)binId : DBNull.Value;
                    cmd.Parameters.Add("@Waktu", SqlDbType.DateTime).Value = waktu;
                    cmd.Parameters.Add("@JarakSensor", SqlDbType.VarChar, 20).Value = jarakCm.ToString("0.0", CultureInfo.InvariantCulture) + " cm";
                    cmd.Parameters.Add("@Kapasitas", SqlDbType.VarChar, 20).Value = kapasitas.ToString("F1", CultureInfo.InvariantCulture) + "%";
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 30).Value = string.IsNullOrWhiteSpace(status) ? "NORMAL" : status;
                    cmd.Parameters.Add("@Alarm", SqlDbType.VarChar, 20).Value = alarm ? "AKTIF" : "MATI";
                    cmd.Parameters.Add("@CreatedBy", SqlDbType.VarChar, 100).Value = string.IsNullOrWhiteSpace(createdBy) ? "Admin" : createdBy;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void UbahRiwayat(Pembacaan pembacaan)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("sp_UpdateMonitoring", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    TambahkanParameterUpdateRiwayat(cmd, pembacaan);
                    try
                    {
                        cmd.ExecuteNonQuery();
                    }
                    catch (SqlException ex)
                    {
                        if (ex.Number != 2812) throw;
                        using (SqlCommand fallback = new SqlCommand(
                            "UPDATE dbo.MonitoringHistory SET Waktu = @Waktu, JarakSensor = @JarakSensor, Kapasitas = @Kapasitas, Status = @Status, Alarm = @Alarm, BinID = @BinID, LastUpdatedBy = @LastUpdatedBy, LastUpdatedDate = GETDATE() WHERE LogID = @LogID AND IsDeleted = 0", conn))
                        {
                            TambahkanParameterUpdateRiwayat(fallback, pembacaan);
                            fallback.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public static void HapusRiwayat(int logId)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                HapusRiwayat(conn, null, logId);
            }
        }

        public static void HapusSemuaRiwayat()
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                List<int> logIds = new List<int>();
                using (SqlCommand cmd = new SqlCommand("SELECT LogID FROM dbo.MonitoringHistory WHERE IsDeleted = 0", conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) logIds.Add(reader.GetInt32(0));
                }

                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (int logId in logIds)
                            HapusRiwayat(conn, transaction, logId);
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private static void HapusRiwayat(SqlConnection conn, SqlTransaction transaction, int logId)
        {
            string aktor = string.IsNullOrWhiteSpace(Program.NamaUserLogin) ? "Admin" : Program.NamaUserLogin;
            using (SqlCommand cmd = new SqlCommand("sp_DeleteMonitoring", conn, transaction))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = logId;
                cmd.Parameters.Add("@LastUpdatedBy", SqlDbType.VarChar, 100).Value = aktor;
                try
                {
                    cmd.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    if (ex.Number != 2812) throw;
                    using (SqlCommand fallback = new SqlCommand(
                        "UPDATE dbo.MonitoringHistory SET IsDeleted = 1, LastUpdatedBy = @LastUpdatedBy, LastUpdatedDate = GETDATE() WHERE LogID = @LogID", conn, transaction))
                    {
                        fallback.Parameters.Add("@LogID", SqlDbType.Int).Value = logId;
                        fallback.Parameters.Add("@LastUpdatedBy", SqlDbType.VarChar, 100).Value = aktor;
                        fallback.ExecuteNonQuery();
                    }
                }
            }
        }

        private static void TambahkanParameterUpdateRiwayat(SqlCommand cmd, Pembacaan pembacaan)
        {
            string aktor = string.IsNullOrWhiteSpace(Program.NamaUserLogin) ? "Admin" : Program.NamaUserLogin;
            cmd.Parameters.Add("@LogID", SqlDbType.Int).Value = pembacaan.LogID;
            cmd.Parameters.Add("@Waktu", SqlDbType.DateTime).Value = pembacaan.Waktu;
            cmd.Parameters.Add("@JarakSensor", SqlDbType.VarChar, 20).Value = pembacaan.JarakCm.ToString("0.0", CultureInfo.InvariantCulture) + " cm";
            cmd.Parameters.Add("@Kapasitas", SqlDbType.VarChar, 20).Value = pembacaan.Kapasitas.ToString("F1", CultureInfo.InvariantCulture) + "%";
            cmd.Parameters.Add("@Status", SqlDbType.VarChar, 30).Value = string.IsNullOrWhiteSpace(pembacaan.StatusText) ? "NORMAL" : pembacaan.StatusText;
            cmd.Parameters.Add("@Alarm", SqlDbType.VarChar, 20).Value = pembacaan.Alarm ? "AKTIF" : "MATI";
            cmd.Parameters.Add("@LastUpdatedBy", SqlDbType.VarChar, 100).Value = aktor;
            cmd.Parameters.Add("@BinID", SqlDbType.Int).Value = pembacaan.BinID > 0 ? (object)pembacaan.BinID : DBNull.Value;
        }
    }
}