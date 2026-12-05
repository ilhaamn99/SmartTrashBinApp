using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    // Halaman Laporan: filter, ringkasan, grafik, tabel, ekspor CSV
    // Data diambil lewat stored procedure sp_GetLaporanMonitoring
    public class PageLaporan : UserControl
    {
        // Format angka sama dengan halaman Monitoring (koma desimal)
        private static readonly CultureInfo Indo = new CultureInfo("id-ID");

        private RoundedPanel kartuFilter, kartuTren, kartuDonut, kartuTabel;
        private DateTimePicker dtDari, dtSampai;
        private ComboBox cboLokasi, cboStatus;
        private Button btnTampil, btnEkspor;
        private Label lblDari, lblSampai, lblLokasi, lblStatus;
        private Label lblJudulTren, lblJudulDonut, lblJudulTabel, lblHasil, lblKosong;
        private StatCard cTotal, cRata, cAlarm, cTerbanyak;
        private LineChart grafik;
        private DonutChart donut;
        private DataGridView dgv;

        private List<Pembacaan> hasil = new List<Pembacaan>();
        private List<TempatSampah> daftarLokasi = new List<TempatSampah>();

        public PageLaporan()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Tema.HijauMuda;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;
            AutoScroll = true;

            BuatKontrol();
            Resize += (s, e) => Susun();
            Susun();
            Tampilkan(false);
        }

        // ===================================================
        //  MEMBUAT KONTROL
        // ===================================================
        private void BuatKontrol()
        {
            // ---------- Kartu filter ----------
            kartuFilter = new RoundedPanel { Radius = 16 };
            lblDari = BuatLabelKecil("Dari tanggal");
            lblSampai = BuatLabelKecil("Sampai tanggal");
            lblLokasi = BuatLabelKecil("Lokasi");
            lblStatus = BuatLabelKecil("Status");

            dtDari = BuatTanggal(DateTime.Today.AddDays(-6));
            dtSampai = BuatTanggal(DateTime.Today);

            cboLokasi = BuatCombo();
            cboLokasi.DropDownWidth = 280;
            MuatLokasi();

            cboStatus = BuatCombo();
            cboStatus.Items.AddRange(new object[] { "Semua Status", "NORMAL", "HAMPIR PENUH", "PENUH" });
            cboStatus.SelectedIndex = 0;

            btnTampil = new Button
            {
                Text = "Refresh",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Tema.Hijau,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnTampil.FlatAppearance.BorderSize = 0;
            btnTampil.Click += (s, e) => { MuatLokasi(); Tampilkan(true); };
            UI.Bulatkan(btnTampil, 10);

            btnEkspor = new Button
            {
                Text = "Ekspor CSV",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = Tema.Hijau,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnEkspor.FlatAppearance.BorderSize = 0;
            btnEkspor.Click += (s, e) => Ekspor();
            UI.Bulatkan(btnEkspor, 10, Tema.Hijau);

            kartuFilter.Controls.AddRange(new Control[]
            {
                lblDari, lblSampai, lblLokasi, lblStatus,
                dtDari, dtSampai, cboLokasi, cboStatus, btnTampil, btnEkspor
            });
            Controls.Add(kartuFilter);

            // ---------- Kartu ringkasan ----------
            cTotal = new StatCard { Judul = "Total Pembacaan", Ikon = "\uE8A5", Warna = Tema.Hijau, Sorot = true };
            cRata = new StatCard { Judul = "Rata-rata Kapasitas", Ikon = "\uE74D", Warna = Tema.HijauStatus };
            cAlarm = new StatCard { Judul = "Jumlah Alarm", Ikon = "\uE7BA", Warna = Tema.Oranye };
            cTerbanyak = new StatCard { Judul = "Status Terbanyak", Ikon = "\uE946", Warna = Tema.Biru };
            Controls.AddRange(new Control[] { cTotal, cRata, cAlarm, cTerbanyak });

            // ---------- Grafik tren ----------
            kartuTren = new RoundedPanel { Radius = 16 };
            lblJudulTren = BuatJudulKartu("Tren Kapasitas Rata-rata");
            grafik = new LineChart { Warna = Tema.HijauStatus };
            kartuTren.Controls.Add(lblJudulTren);
            kartuTren.Controls.Add(grafik);
            Controls.Add(kartuTren);

            // ---------- Donut ----------
            kartuDonut = new RoundedPanel { Radius = 16 };
            lblJudulDonut = BuatJudulKartu("Distribusi Status");
            donut = new DonutChart();
            kartuDonut.Controls.Add(lblJudulDonut);
            kartuDonut.Controls.Add(donut);
            Controls.Add(kartuDonut);

            // ---------- Tabel ----------
            kartuTabel = new RoundedPanel { Radius = 16 };
            lblJudulTabel = BuatJudulKartu("Detail Pembacaan");
            lblHasil = new Label
            {
                AutoSize = true,
                ForeColor = Tema.TeksRedup,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            };

            dgv = new DataGridView();
            dgv.Columns.Add("colWaktu", "WAKTU");
            dgv.Columns.Add("colLokasi", "LOKASI");
            dgv.Columns.Add("colJarak", "JARAK");
            dgv.Columns.Add("colKap", "KAPASITAS");
            dgv.Columns.Add("colStatus", "STATUS");
            dgv.Columns.Add("colAlarm", "ALARM");
            TabelGaya.Terapkan(dgv);
            dgv.RowTemplate.Height = 40;
            dgv.Columns["colWaktu"].FillWeight = 22;
            dgv.Columns["colLokasi"].FillWeight = 26;
            dgv.Columns["colJarak"].FillWeight = 12;
            dgv.Columns["colKap"].FillWeight = 14;
            dgv.Columns["colStatus"].FillWeight = 18;
            dgv.Columns["colAlarm"].FillWeight = 10;
            dgv.CellPainting += Dgv_CellPainting;

            lblKosong = new Label
            {
                Text = "Tidak ada data pada filter yang dipilih.",
                ForeColor = Tema.TeksRedup,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F)
            };
            dgv.Controls.Add(lblKosong);

            kartuTabel.Controls.Add(lblJudulTabel);
            kartuTabel.Controls.Add(lblHasil);
            kartuTabel.Controls.Add(dgv);
            Controls.Add(kartuTabel);
        }

        private Label BuatLabelKecil(string teks)
        {
            return new Label
            {
                Text = teks,
                AutoSize = true,
                ForeColor = Tema.TeksRedup,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
            };
        }

        private Label BuatJudulKartu(string teks)
        {
            return new Label
            {
                Text = teks,
                AutoSize = true,
                ForeColor = Tema.TeksGelap,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
        }

        private DateTimePicker BuatTanggal(DateTime nilai)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd MMM yyyy",
                Font = new Font("Segoe UI", 10F),
                Value = nilai
            };
        }

        private ComboBox BuatCombo()
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F)
            };
        }

        // Isi dropdown lokasi dari database (mempertahankan pilihan lama)
        private void MuatLokasi()
        {
            int idLama = 0;
            if (cboLokasi.SelectedIndex > 0 && cboLokasi.SelectedIndex - 1 < daftarLokasi.Count)
                idLama = daftarLokasi[cboLokasi.SelectedIndex - 1].BinID;

            daftarLokasi = DataStore.Tong.Where(x => !x.IsDeleted).OrderBy(x => x.Kode).ToList();

            cboLokasi.Items.Clear();
            cboLokasi.Items.Add("Semua Lokasi");
            foreach (TempatSampah t in daftarLokasi)
                cboLokasi.Items.Add(t.Kode + " - " + t.NamaLokasi);

            int idx = daftarLokasi.FindIndex(x => x.BinID == idLama);
            cboLokasi.SelectedIndex = idx >= 0 ? idx + 1 : 0;
        }

        private static string LokasiTeks(Pembacaan p)
        {
            if (string.IsNullOrEmpty(p.KodeTong) || p.KodeTong == "-") return "-";
            return p.KodeTong + " - " + p.NamaLokasi;
        }

        // ===================================================
        //  LAYOUT
        // ===================================================
        private void Susun()
        {
            if (AutoScrollPosition.Y != 0) AutoScrollPosition = Point.Empty;

            const int pad = 24, oy = 20, gap = 16;
            int w = ClientSize.Width - pad * 2;
            int h = ClientSize.Height;
            if (w < 500 || h < 200) return;

            // ----- Filter (tinggi 68) -----
            int filterH = 68;
            kartuFilter.SetBounds(pad, oy, w, filterH);
            int x = 20;
            lblDari.Location = new Point(x, 9);
            dtDari.SetBounds(x, 30, 140, 28); x += 140 + 14;
            lblSampai.Location = new Point(x, 9);
            dtSampai.SetBounds(x, 30, 140, 28); x += 140 + 14;
            lblLokasi.Location = new Point(x, 9);
            cboLokasi.SetBounds(x, 30, 200, 28); x += 200 + 14;
            lblStatus.Location = new Point(x, 9);
            cboStatus.SetBounds(x, 30, 150, 28); x += 150 + 18;
            btnTampil.SetBounds(x, 26, 110, 36);
            btnEkspor.SetBounds(w - 20 - 130, 26, 130, 36);

            // ----- Ringkasan (tinggi 92) -----
            int statY = oy + filterH + gap;
            int cw = (w - gap * 3) / 4;
            cTotal.SetBounds(pad, statY, cw, 92);
            cRata.SetBounds(pad + (cw + gap), statY, cw, 92);
            cAlarm.SetBounds(pad + (cw + gap) * 2, statY, cw, 92);
            cTerbanyak.SetBounds(pad + (cw + gap) * 3, statY, w - (cw + gap) * 3, 92);

            // ----- Grafik (tinggi 190) -----
            int chartY = statY + 92 + gap;
            int chartH = 190;
            int trenW = (int)((w - gap) * 0.62);
            kartuTren.SetBounds(pad, chartY, trenW, chartH);
            kartuDonut.SetBounds(pad + trenW + gap, chartY, w - trenW - gap, chartH);

            lblJudulTren.Location = new Point(20, 14);
            grafik.SetBounds(12, 44, kartuTren.Width - 24, chartH - 52);
            lblJudulDonut.Location = new Point(20, 14);
            donut.SetBounds(12, 44, kartuDonut.Width - 24, chartH - 52);

            // ----- Tabel -----
            int tabelY = chartY + chartH + gap;
            int minTabel = 190;
            kartuTabel.SetBounds(pad, tabelY, w, Math.Max(minTabel, h - tabelY - 16));
            lblJudulTabel.Location = new Point(20, 14);
            lblHasil.Location = new Point(kartuTabel.Width - 20 - lblHasil.Width, 18);
            dgv.SetBounds(10, 46, kartuTabel.Width - 20, kartuTabel.Height - 56);
            lblKosong.SetBounds(0, dgv.ColumnHeadersHeight + 20, dgv.Width, 40);

            AutoScrollMinSize = new Size(0, tabelY + minTabel + 16);
        }

        // ===================================================
        //  DATA
        // ===================================================
        private void Tampilkan(bool tampilPesan)
        {
            DateTime dari = dtDari.Value.Date;
            DateTime sampai = dtSampai.Value.Date;

            if (dari > sampai)
            {
                if (tampilPesan)
                    Notif.Tampil(FindForm(), "Rentang Tanggal Salah",
                        "Tanggal awal tidak boleh lebih besar dari tanggal akhir.", NotifType.Peringatan);
                return;
            }

            int binId = 0;
            if (cboLokasi.SelectedIndex > 0 && cboLokasi.SelectedIndex - 1 < daftarLokasi.Count)
                binId = daftarLokasi[cboLokasi.SelectedIndex - 1].BinID;

            string status = cboStatus.SelectedIndex > 0 ? (string)cboStatus.SelectedItem : null;

            // Filter dikerjakan database lewat sp_GetLaporanMonitoring
            hasil = DataStore.LaporanMonitoring(dari, sampai, binId, status);

            IsiRingkasan();
            IsiGrafik();
            IsiTabel();
            Susun();
        }

        private void IsiRingkasan()
        {
            int total = hasil.Count;
            double rata = total > 0 ? hasil.Average(p => p.Kapasitas) : 0;
            int alarm = hasil.Count(p => p.Alarm);

            string terbanyak = "-";
            if (total > 0)
                terbanyak = hasil.GroupBy(p => p.StatusText)
                                 .OrderByDescending(x => x.Count())
                                 .First().Key;

            cTotal.Nilai = total.ToString("N0", Indo); cTotal.Keterangan = "pada rentang terpilih";
            cRata.Nilai = rata.ToString("F1", Indo) + "%"; cRata.Keterangan = "kapasitas rata-rata";
            cAlarm.Nilai = alarm.ToString("N0", Indo); cAlarm.Keterangan = "kapasitas ≥ 70%";
            cTerbanyak.Nilai = terbanyak; cTerbanyak.Keterangan = "paling sering muncul";
            cTerbanyak.Warna = total > 0 ? Tema.WarnaStatus(terbanyak) : Tema.Biru;

            foreach (StatCard c in new[] { cTotal, cRata, cAlarm, cTerbanyak }) c.Invalidate();
        }

        private void IsiGrafik()
        {
            grafik.Nilai.Clear();
            grafik.Label.Clear();

            var perHari = hasil.GroupBy(p => p.Waktu.Date).OrderBy(x => x.Key).ToList();
            if (perHari.Count >= 2)
            {
                foreach (var x in perHari)
                {
                    grafik.Nilai.Add(x.Average(p => p.Kapasitas));
                    grafik.Label.Add(x.Key.ToString("dd/MM"));
                }
                lblJudulTren.Text = "Tren Kapasitas Rata-rata per Hari";
            }
            else
            {
                foreach (Pembacaan p in hasil.OrderBy(q => q.Waktu))
                {
                    grafik.Nilai.Add(p.Kapasitas);
                    grafik.Label.Add(p.Waktu.ToString("HH:mm"));
                }
                lblJudulTren.Text = "Tren Kapasitas";
            }
            grafik.Invalidate();

            donut.Data.Clear();
            donut.Data.Add(new DonutChart.Irisan { Nama = "Normal", Nilai = hasil.Count(p => p.StatusText == "NORMAL"), Warna = Tema.HijauStatus });
            donut.Data.Add(new DonutChart.Irisan { Nama = "Hampir Penuh", Nilai = hasil.Count(p => p.StatusText == "HAMPIR PENUH"), Warna = Tema.Oranye });
            donut.Data.Add(new DonutChart.Irisan { Nama = "Penuh", Nilai = hasil.Count(p => p.StatusText == "PENUH"), Warna = Tema.Merah });
            donut.TeksTengah = hasil.Count.ToString("N0", Indo);
            donut.SubTengah = "pembacaan";
            donut.Invalidate();
        }

        private void IsiTabel()
        {
            dgv.Rows.Clear();
            foreach (Pembacaan p in hasil.Take(500))
            {
                int i = dgv.Rows.Add(
                    p.Waktu.ToString("dd/MM/yyyy HH:mm"),
                    LokasiTeks(p),
                    p.JarakCm.ToString("0.0", Indo) + " cm",
                    p.Kapasitas.ToString("F1", Indo) + "%",
                    p.StatusText,
                    p.Alarm ? "AKTIF" : "MATI");

                DataGridViewCell sel = dgv.Rows[i].Cells["colAlarm"];
                sel.Style.ForeColor = p.Alarm ? Tema.Merah : Tema.HijauStatus;
                sel.Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
            dgv.ClearSelection();

            lblKosong.Visible = hasil.Count == 0;
            lblHasil.Text = hasil.Count > 500
                ? "Menampilkan 500 dari " + hasil.Count + " data"
                : hasil.Count + " data";
        }

        private void Dgv_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dgv.Columns[e.ColumnIndex].Name != "colStatus") return;

            e.Handled = true;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                                  DataGridViewPaintParts.Border |
                                  DataGridViewPaintParts.SelectionBackground);

            string teks = Convert.ToString(e.Value);
            Pil.Gambar(e.Graphics, e.CellBounds, teks, Tema.WarnaStatus(teks));
        }

        // ===================================================
        //  EKSPOR
        // ===================================================
        private void Ekspor()
        {
            if (hasil.Count == 0)
            {
                Notif.Tampil(FindForm(), "Tidak Ada Data",
                    "Tidak ada data untuk diekspor. Ubah filter lalu klik Refresh.", NotifType.Info);
                return;
            }

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "File CSV (*.csv)|*.csv";
                dlg.FileName = "Laporan_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Waktu;Kode;Lokasi;Jarak (cm);Kapasitas (%);Status;Alarm");
                    foreach (Pembacaan p in hasil)
                    {
                        sb.AppendLine(string.Join(";", new[]
                        {
                            p.Waktu.ToString("dd/MM/yyyy HH:mm"),
                            p.KodeTong,
                            "\"" + p.NamaLokasi + "\"",
                            p.JarakCm.ToString("0.0", Indo),
                            p.Kapasitas.ToString("F1", Indo),
                            p.StatusText,
                            p.Alarm ? "AKTIF" : "MATI"
                        }));
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));

                    Notif.Tampil(FindForm(), "Ekspor Berhasil",
                        "Laporan disimpan di:\n" + dlg.FileName, NotifType.Sukses);
                }
                catch (Exception ex)
                {
                    Notif.Tampil(FindForm(), "Gagal Mengekspor", ex.Message, NotifType.Error);
                }
            }
        }
    }
}