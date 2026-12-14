using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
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
        private Button btnTampil, btnCetak, btnEkspor;
        private Label lblDari, lblSampai, lblLokasi, lblStatus;
        private int indeksCetak, halamanCetak;
        private Label lblJudulTren, lblJudulDonut, lblJudulTabel, lblHasil, lblKosong;
        private StatCard cTotal, cRata, cAlarm, cTerbanyak;
        private LineChart grafik;
        private DonutChart donut;
        private DataGridView dgv;

        private List<Pembacaan> hasil = new List<Pembacaan>();
        private List<TempatSampah> daftarLokasi = new List<TempatSampah>();
        private readonly Font fBoldCell = new Font("Segoe UI", 9F, FontStyle.Bold);
        private bool sedangMuatFilter = false;
        private bool sedangProses = false;

        public PageLaporan()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Tema.HijauMuda;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;
            AutoScroll = false;

            BuatKontrol();
            VisibleChanged += PageLaporan_VisibleChanged;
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
            dtDari.ValueChanged += (s, e) => { if (!sedangMuatFilter && dtDari.Value.Date <= dtSampai.Value.Date) Tampilkan(false); };
            dtSampai.ValueChanged += (s, e) => { if (!sedangMuatFilter && dtDari.Value.Date <= dtSampai.Value.Date) Tampilkan(false); };

            cboLokasi = BuatCombo();
            cboLokasi.DropDownWidth = 280;
            MuatLokasi();
            cboLokasi.SelectedIndexChanged += (s, e) => { if (!sedangMuatFilter) Tampilkan(true); };

            cboStatus = BuatCombo();
            cboStatus.Items.AddRange(new object[] { "Semua Status", "NORMAL", "HAMPIR PENUH", "PENUH" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += (s, e) => { if (!sedangMuatFilter) Tampilkan(true); };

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

            btnCetak = new Button
            {
                Text = "Cetak / PDF",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Tema.Biru,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnCetak.FlatAppearance.BorderSize = 0;
            btnCetak.Click += (s, e) => Cetak();
            UI.Bulatkan(btnCetak, 10);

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
                dtDari, dtSampai, cboLokasi, cboStatus, btnTampil, btnCetak, btnEkspor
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
            sedangMuatFilter = true;
            try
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
            finally
            {
                sedangMuatFilter = false;
            }
        }

        private static string LokasiTeks(Pembacaan p)
        {
            if (string.IsNullOrEmpty(p.KodeTong) || p.KodeTong == "-") return "-";
            return p.KodeTong + " - " + p.NamaLokasi;
        }

        // ===================================================
        //  LAYOUT
        // ===================================================
        public void SesuaikanUkuranKonten()
        {
            Susun();
        }

        private void Susun()
        {
            const int pad = 24, oy = 20, gap = 16;
            int ox = pad;
            int w = ClientSize.Width - pad * 2;
            if (w < 460) return;

            SuspendLayout();
            try
            {
                // ----- Filter (jarak vertikal 14px antara baris input dan baris tombol aksi) -----
                bool tombolSatuBaris = w >= 1120;
                int filterH = tombolSatuBaris ? 68 : 120;
                kartuFilter.SetBounds(ox, oy, w, filterH);

                int jarakField = w < 800 ? 8 : 14;
                float skalaField = Math.Min(1f, (w - 64) / 630f);
                int lebarTanggal = Math.Max(95, (int)(140 * skalaField));
                int lebarLokasi = Math.Max(130, (int)(200 * skalaField));
                int lebarStatus = Math.Max(110, (int)(150 * skalaField));
                int x = 20;
                lblDari.Location = new Point(x, 9);
                dtDari.SetBounds(x, 30, lebarTanggal, 28); x += lebarTanggal + jarakField;
                lblSampai.Location = new Point(x, 9);
                dtSampai.SetBounds(x, 30, lebarTanggal, 28); x += lebarTanggal + jarakField;
                lblLokasi.Location = new Point(x, 9);
                cboLokasi.SetBounds(x, 30, lebarLokasi, 28); x += lebarLokasi + jarakField;
                lblStatus.Location = new Point(x, 9);
                cboStatus.SetBounds(x, 30, lebarStatus, 28);

                const int lebarTampil = 110, lebarCetak = 120, lebarEkspor = 130, jarakTombol = 8;
                int awalTombol = w - 20 - lebarTampil - lebarCetak - lebarEkspor - jarakTombol * 2;
                int yTombol = tombolSatuBaris ? 26 : 72; // 30 + 28 + 14 = 72 (jarak vertikal 14px)
                btnTampil.SetBounds(awalTombol, yTombol, lebarTampil, 36);
                btnCetak.SetBounds(awalTombol + lebarTampil + jarakTombol, yTombol, lebarCetak, 36);
                btnEkspor.SetBounds(awalTombol + lebarTampil + jarakTombol + lebarCetak + jarakTombol, yTombol, lebarEkspor, 36);

                // ----- Ringkasan (tinggi 92) -----
                int statY = oy + filterH + gap;
                int cw = (w - gap * 3) / 4;
                cTotal.SetBounds(ox, statY, cw, 92);
                cRata.SetBounds(ox + (cw + gap), statY, cw, 92);
                cAlarm.SetBounds(ox + (cw + gap) * 2, statY, cw, 92);
                cTerbanyak.SetBounds(ox + (cw + gap) * 3, statY, w - (cw + gap) * 3, 92);

                // ----- Grafik (tinggi 190) -----
                int chartY = statY + 92 + gap;
                int chartH = 190;
                int trenW = (int)((w - gap) * 0.62);
                kartuTren.SetBounds(ox, chartY, trenW, chartH);
                kartuDonut.SetBounds(ox + trenW + gap, chartY, w - trenW - gap, chartH);

                lblJudulTren.Location = new Point(20, 14);
                grafik.SetBounds(12, 44, kartuTren.Width - 24, chartH - 52);
                lblJudulDonut.Location = new Point(20, 14);
                donut.SetBounds(12, 44, kartuDonut.Width - 24, chartH - 52);

                // ----- Tabel Detail Pembacaan (tinggi tetap 360px untuk DataGridView) -----
                int tabelY = chartY + chartH + gap;
                const int tinggiDgv = 360;
                int tinggiKartuTabel = tinggiDgv + 56;
                kartuTabel.SetBounds(ox, tabelY, w, tinggiKartuTabel);
                lblJudulTabel.Location = new Point(20, 14);
                lblHasil.Location = new Point(kartuTabel.Width - 20 - lblHasil.Width, 18);
                dgv.SetBounds(10, 46, kartuTabel.Width - 20, tinggiDgv);
                lblKosong.SetBounds(0, dgv.ColumnHeadersHeight + 20, dgv.Width, 40);

                int parentH = Parent != null ? Parent.ClientSize.Height : 0;
                int targetH = Math.Max(parentH, kartuTabel.Bottom + 30);
                if (Height != targetH) Height = targetH;
            }
            finally
            {
                ResumeLayout(false);
            }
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
                terbanyak = hasil.GroupBy(p => string.IsNullOrWhiteSpace(p.StatusText) ? "NORMAL" : p.StatusText)
                                 .OrderByDescending(x => x.Count())
                                 .First().Key;

            cTotal.Nilai = total.ToString("N0", Indo); cTotal.Keterangan = "pada rentang terpilih";
            cRata.Nilai = rata.ToString("F1", Indo) + "%"; cRata.Keterangan = "kapasitas rata-rata";
            cAlarm.Nilai = alarm.ToString("N0", Indo); cAlarm.Keterangan = "kapasitas ≥ 70%";
            cTerbanyak.Nilai = terbanyak; cTerbanyak.Keterangan = "paling sering muncul";
            cTerbanyak.Warna = total > 0 ? Tema.WarnaStatus(terbanyak) : Tema.Biru;

            foreach (StatCard c in new[] { cTotal, cRata, cAlarm, cTerbanyak }) c.Invalidate();
        }

        private void PageLaporan_VisibleChanged(object sender, EventArgs e)
        {
            if (Visible && grafik != null) grafik.MulaiAnimasi();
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
            foreach (Pembacaan p in hasil)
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
                sel.Style.Font = fBoldCell;
            }
            dgv.ClearSelection();

            lblKosong.Visible = hasil.Count == 0;
            lblHasil.Text = hasil.Count + " data";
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
        //  CETAK
        // ===================================================
        private void Cetak()
        {
            if (sedangProses) return;
            if (hasil.Count == 0)
            {
                Notif.Tampil(FindForm(), "Tidak Ada Data",
                    "Tidak ada data untuk dicetak. Ubah filter lalu klik Refresh.", NotifType.Info);
                return;
            }

            sedangProses = true;
            btnCetak.Enabled = false;
            try
            {
                using (PrintDocument dokumen = new PrintDocument())
                {
                    dokumen.DocumentName = "Laporan Monitoring Smart Trash Bin";
                    dokumen.DefaultPageSettings.PaperSize = new PaperSize("A4", 827, 1169);
                    dokumen.DefaultPageSettings.Landscape = true;
                    dokumen.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);
                    dokumen.BeginPrint += (s, e) => { indeksCetak = 0; halamanCetak = 1; };
                    dokumen.PrintPage += DokumenCetak_PrintPage;

                    using (PrintPreviewDialog pratinjau = new PrintPreviewDialog())
                    {
                        pratinjau.Document = dokumen;
                        pratinjau.Text = "Pratinjau Cetak Laporan";
                        pratinjau.Width = 1000;
                        pratinjau.Height = 700;
                        pratinjau.ShowDialog(FindForm());
                    }
                }
            }
            catch (Exception ex)
            {
                Notif.Tampil(FindForm(), "Gagal Mencetak", ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProses = false;
                if (!IsDisposed) btnCetak.Enabled = true;
            }
        }

        private void DokumenCetak_PrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle area = e.MarginBounds;
            float kiri = area.Left;
            float lebar = area.Width;
            float y = area.Top;
            float batasFooter = area.Bottom - 32;

            using (Font fontLogoKop = new Font("Segoe UI", 13F, FontStyle.Bold))
            using (Font fontSubKop = new Font("Segoe UI", 8.5F))
            using (Font fontJudul = new Font("Segoe UI", 14F, FontStyle.Bold))
            using (Font fontSubjudul = new Font("Segoe UI", 9F))
            using (Font fontBagian = new Font("Segoe UI", 10F, FontStyle.Bold))
            using (Font fontTabel = new Font("Segoe UI", 8F))
            using (Font fontTabelTebal = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (Font fontRingkasan = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (Font fontKecil = new Font("Segoe UI", 7F))
            using (SolidBrush kuasTeks = new SolidBrush(Tema.TeksGelap))
            using (SolidBrush kuasRedup = new SolidBrush(Tema.TeksRedup))
            using (SolidBrush kuasUtama = new SolidBrush(Tema.Hijau))
            using (SolidBrush kuasHijauTua = new SolidBrush(Color.FromArgb(13, 92, 52)))
            using (SolidBrush kuasLatar = new SolidBrush(Tema.HijauMuda))
            using (SolidBrush kuasBaris = new SolidBrush(Color.White))
            using (SolidBrush kuasBarisAlternatif = new SolidBrush(Color.FromArgb(245, 249, 246)))
            using (SolidBrush kuasAlarm = new SolidBrush(Tema.Merah))
            using (Pen penaBorderTua = new Pen(kuasHijauTua, 2.5F))
            using (Pen penaGaris = new Pen(Color.FromArgb(210, 220, 214)))
            using (StringFormat formatTengah = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat formatKiri = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat formatKanan = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                // ===== KOP SURAT (Hanya halaman pertama) =====
                if (halamanCetak == 1)
                {
                    // Logo dengan GDI+
                    float logoX = kiri;
                    float logoY = y;
                    float logoSize = 40;
                    GambarLogoTrashBin(g, logoX, logoY, logoSize);

                    // Kop teks di sebelah kanan logo
                    float kopX = kiri + logoSize + 12;
                    float kopLebar = lebar - logoSize - 12;
                    g.DrawString("SMART TRASH BIN MONITORING SYSTEM", fontLogoKop, kuasHijauTua,
                        new RectangleF(kopX, logoY + 2, kopLebar, 18), formatKiri);
                    g.DrawString("Sistem Pemantauan Kapasitas Tempat Sampah Berbasis Sensor Real-Time", fontSubKop, kuasRedup,
                        new RectangleF(kopX, logoY + 20, kopLebar, 16), formatKiri);

                    y += logoSize + 8;

                    // Garis pemisah ganda (double border hijau)
                    g.DrawLine(penaBorderTua, kiri, y, kiri + lebar, y);
                    y += 3;
                    g.DrawLine(penaBorderTua, kiri, y, kiri + lebar, y);
                    y += 12;
                }

                // ===== JUDUL LAPORAN =====
                string judul = "LAPORAN MONITORING SMART TRASH BIN";
                if (halamanCetak > 1) judul += " (Lanjutan)";
                g.DrawString(judul, fontJudul, kuasHijauTua, kiri, y);
                y += 20;

                // ===== PERIODE & FILTER =====
                g.DrawString("Periode: " + dtDari.Value.ToString("dd MMMM yyyy", Indo) + " hingga " +
                    dtSampai.Value.ToString("dd MMMM yyyy", Indo), fontSubjudul, kuasTeks, kiri, y);
                y += 14;
                g.DrawString("Lokasi: " + cboLokasi.Text + "   •   Status: " + cboStatus.Text,
                    fontSubjudul, kuasTeks, kiri, y);
                y += 16;

                // ===== KARTU KPI (Hanya halaman pertama) =====
                if (halamanCetak == 1)
                {
                    int total = hasil.Count;
                    double rata = total > 0 ? hasil.Average(p => p.Kapasitas) : 0;
                    int alarm = hasil.Count(p => p.Alarm);
                    string terbanyak = total > 0
                        ? hasil.GroupBy(p => string.IsNullOrWhiteSpace(p.StatusText) ? "NORMAL" : p.StatusText)
                               .OrderByDescending(grup => grup.Count()).First().Key
                        : "-";
                    string[] labelRingkasan = { "Total Pembacaan", "Rata-rata Kapasitas", "Jumlah Alarm", "Status Terbanyak" };
                    string[] nilaiRingkasan =
                    {
                        total.ToString("N0", Indo),
                        rata.ToString("F1", Indo) + "%",
                        alarm.ToString("N0", Indo),
                        terbanyak
                    };
                    float lebarKartu = lebar / labelRingkasan.Length;
                    for (int i = 0; i < labelRingkasan.Length; i++)
                    {
                        float xKartu = kiri + i * lebarKartu;
                        g.FillRectangle(kuasLatar, xKartu, y, lebarKartu - 5, 42);
                        g.DrawRectangle(penaGaris, xKartu, y, lebarKartu - 5, 42);
                        g.DrawString(labelRingkasan[i], fontSubjudul, kuasRedup,
                            new RectangleF(xKartu + 6, y + 3, lebarKartu - 17, 14), formatKiri);
                        g.DrawString(nilaiRingkasan[i], fontRingkasan, kuasHijauTua,
                            new RectangleF(xKartu + 6, y + 19, lebarKartu - 17, 18), formatKiri);
                    }
                    y += 50;
                }

                g.DrawString("DETAIL PEMBACAAN", fontBagian, kuasHijauTua, kiri, y);
                y += 18;

                string[] judulKolom = { "No", "Waktu", "Lokasi", "Jarak (cm)", "Kapasitas (%)", "Status", "Alarm" };
                float[] proporsiKolom = { 0.06F, 0.17F, 0.30F, 0.11F, 0.13F, 0.13F, 0.10F };
                float[] lebarKolom = new float[proporsiKolom.Length];
                float xKolom = kiri;
                float tinggiHeader = 26;
                for (int i = 0; i < proporsiKolom.Length; i++)
                {
                    lebarKolom[i] = lebar * proporsiKolom[i];
                    g.FillRectangle(kuasHijauTua, xKolom, y, lebarKolom[i], tinggiHeader);
                    g.DrawRectangle(penaGaris, xKolom, y, lebarKolom[i], tinggiHeader);
                    g.DrawString(judulKolom[i], fontTabelTebal, Brushes.White,
                        new RectangleF(xKolom + 3, y + 2, lebarKolom[i] - 6, tinggiHeader - 4), formatTengah);
                    xKolom += lebarKolom[i];
                }
                y += tinggiHeader;

                while (indeksCetak < hasil.Count)
                {
                    Pembacaan p = hasil[indeksCetak];
                    string lokasi = LokasiTeks(p);
                    float tinggiLokasi = g.MeasureString(lokasi, fontTabel, Math.Max(1, (int)(lebarKolom[2] - 10))).Height;
                    float tinggiBaris = Math.Min(72, Math.Max(28, tinggiLokasi + 8));
                    if (y + tinggiBaris > batasFooter) break;

                    string[] nilaiKolom =
                    {
                        (indeksCetak + 1).ToString("N0", Indo),
                        p.Waktu.ToString("dd/MM/yyyy HH:mm"),
                        lokasi,
                        p.JarakCm.ToString("0.0", Indo),
                        p.Kapasitas.ToString("F1", Indo),
                        p.StatusText,
                        p.Alarm ? "AKTIF" : "MATI"
                    };
                    xKolom = kiri;
                    for (int i = 0; i < nilaiKolom.Length; i++)
                    {
                        RectangleF sel = new RectangleF(xKolom, y, lebarKolom[i], tinggiBaris);
                        g.FillRectangle(indeksCetak % 2 == 0 ? kuasBaris : kuasBarisAlternatif, sel);
                        g.DrawRectangle(penaGaris, sel.X, sel.Y, sel.Width, sel.Height);
                        StringFormat format = i == 2 ? formatKiri : formatTengah;
                        Brush kuas = i == 6 && p.Alarm ? kuasAlarm : kuasTeks;
                        g.DrawString(nilaiKolom[i], fontTabel, kuas,
                            new RectangleF(sel.X + 4, sel.Y + 2, sel.Width - 8, sel.Height - 4), format);
                        xKolom += lebarKolom[i];
                    }
                    y += tinggiBaris;
                    indeksCetak++;
                }

                // ===== FOOTER =====
                g.DrawLine(penaGaris, kiri, area.Bottom - 28, kiri + lebar, area.Bottom - 28);
                string footerKiri = "Dicetak oleh: " + (string.IsNullOrWhiteSpace(Program.NamaUserLogin) ? "Admin" : Program.NamaUserLogin) + " • SmartTrashBinApp";
                g.DrawString(footerKiri, fontKecil, kuasRedup,
                    new RectangleF(kiri, area.Bottom - 24, lebar * 0.6F, 16), formatKiri);
                g.DrawString("Halaman " + halamanCetak.ToString(Indo), fontKecil, kuasRedup,
                    new RectangleF(kiri, area.Bottom - 24, lebar, 16), formatKanan);

                e.HasMorePages = indeksCetak < hasil.Count;
                if (e.HasMorePages) halamanCetak++;
            }
        }

        private void GambarLogoTrashBin(Graphics g, float x, float y, float ukuran)
        {
            // Gambar logo trash bin menggunakan GDI+ dengan warna tema hijau tua
            Color warnaTua = Color.FromArgb(13, 92, 52);
            using (Pen penaTua = new Pen(warnaTua, 1.5F))
            using (SolidBrush kuasHijauTua = new SolidBrush(warnaTua))
            using (SolidBrush kuasHijauMuda = new SolidBrush(Tema.HijauMuda))
            {
                float padding = ukuran * 0.1F;
                float dalamTong = ukuran - padding * 2;
                float tinggiTutup = ukuran * 0.15F;
                float tinggiTong = ukuran * 0.65F;
                float tinggiAlas = ukuran * 0.15F;

                // Tutup (atas)
                g.FillRectangle(kuasHijauTua, x + padding * 0.5F, y + padding, ukuran - padding, tinggiTutup);
                g.DrawRectangle(penaTua, x + padding * 0.5F, y + padding, ukuran - padding, tinggiTutup);

                // Tong utama
                g.FillRectangle(kuasHijauTua, x + padding, y + padding + tinggiTutup, dalamTong, tinggiTong);
                g.DrawRectangle(penaTua, x + padding, y + padding + tinggiTutup, dalamTong, tinggiTong);

                // Alas
                g.FillRectangle(kuasHijauTua, x + padding * 0.5F, y + padding + tinggiTutup + tinggiTong, ukuran - padding, tinggiAlas);
                g.DrawRectangle(penaTua, x + padding * 0.5F, y + padding + tinggiTutup + tinggiTong, ukuran - padding, tinggiAlas);

                // Panah daur ulang di tengah (3 anak panah)
                float pusatX = x + ukuran / 2;
                float pusatY = y + ukuran * 0.5F;
                float radiusKurva = ukuran * 0.15F;

                for (int i = 0; i < 3; i++)
                {
                    double angle = (i * 120 - 90) * Math.PI / 180;
                    float px = pusatX + radiusKurva * (float)Math.Cos(angle);
                    float py = pusatY + radiusKurva * (float)Math.Sin(angle);
                    float px2 = pusatX + radiusKurva * 1.5F * (float)Math.Cos(angle);
                    float py2 = pusatY + radiusKurva * 1.5F * (float)Math.Sin(angle);
                    g.DrawLine(penaTua, px, py, px2, py2);
                }
            }
        }

        // ===================================================
        //  EKSPOR
        // ===================================================
        private void Ekspor()
        {
            if (sedangProses) return;
            if (hasil.Count == 0)
            {
                Notif.Tampil(FindForm(), "Tidak Ada Data",
                    "Tidak ada data untuk diekspor. Ubah filter lalu klik Refresh.", NotifType.Info);
                return;
            }

            sedangProses = true;
            btnEkspor.Enabled = false;
            try
            {
                using (SaveFileDialog dlg = new SaveFileDialog())
                {
                    dlg.Filter = "File CSV (*.csv)|*.csv";
                    dlg.FileName = "Laporan_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                    if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

                try
                {
                    StringBuilder sb = new StringBuilder();

                    // Baris separator untuk Excel agar otomatis memisahkan kolom
                    sb.AppendLine("sep=;");

                    // ===== HEADER INFORMASI LAPORAN =====
                    sb.AppendLine("LAPORAN MONITORING SMART TRASH BIN");
                    sb.AppendLine();

                    // Periode dan Filter
                    sb.AppendLine("Periode: " + dtDari.Value.ToString("dd MMMM yyyy", Indo) + " hingga " +
                        dtSampai.Value.ToString("dd MMMM yyyy", Indo));
                    sb.AppendLine("Lokasi: " + cboLokasi.Text);
                    sb.AppendLine("Status: " + cboStatus.Text);
                    sb.AppendLine("Dicetak pada: " + DateTime.Now.ToString("dd MMMM yyyy HH:mm:ss", Indo));
                    sb.AppendLine("Dicetak oleh: " + (string.IsNullOrWhiteSpace(Program.NamaUserLogin) ? "Admin" : Program.NamaUserLogin));
                    sb.AppendLine();

                    // ===== RINGKASAN STATISTIK =====
                    int total = hasil.Count;
                    double rata = total > 0 ? hasil.Average(p => p.Kapasitas) : 0;
                    int alarm = hasil.Count(p => p.Alarm);
                    string terbanyak = total > 0
                        ? hasil.GroupBy(p => string.IsNullOrWhiteSpace(p.StatusText) ? "NORMAL" : p.StatusText)
                               .OrderByDescending(grup => grup.Count()).First().Key
                        : "-";

                    sb.AppendLine("RINGKASAN STATISTIK");
                    sb.AppendLine("Total Pembacaan;" + total.ToString("N0", Indo));
                    sb.AppendLine("Rata-rata Kapasitas;" + rata.ToString("F1", Indo) + "%");
                    sb.AppendLine("Jumlah Alarm;" + alarm.ToString("N0", Indo));
                    sb.AppendLine("Status Terbanyak;" + terbanyak);
                    sb.AppendLine();

                    // ===== HEADER TABEL DETAIL =====
                    sb.AppendLine("DETAIL PEMBACAAN");
                    sb.AppendLine("Waktu;Kode Tong;Lokasi;Jarak (cm);Kapasitas (%);Status;Alarm");

                    // ===== DATA DETAIL =====
                    foreach (Pembacaan p in hasil)
                    {
                        string kodeAman = (p.KodeTong ?? "-").Replace("\"", "\"\"");
                        string lokasiAman = (p.NamaLokasi ?? "-").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
                        string statusAman = string.IsNullOrWhiteSpace(p.StatusText) ? "NORMAL" : p.StatusText;
                        sb.AppendLine(string.Join(";", new[]
                        {
                            p.Waktu.ToString("dd/MM/yyyy HH:mm"),
                            kodeAman,
                            "\"" + lokasiAman + "\"",
                            p.JarakCm.ToString("0.0", Indo),
                            p.Kapasitas.ToString("F1", Indo),
                            statusAman,
                            p.Alarm ? "AKTIF" : "MATI"
                        }));
                    }

                    // ===== RINGKASAN AKHIR =====
                    sb.AppendLine();
                    sb.AppendLine("RINGKASAN AKHIR");
                    sb.AppendLine("Rata-rata Kapasitas;" + rata.ToString("F1", Indo) + "%");
                    sb.AppendLine("Jumlah Data;" + total.ToString("N0", Indo));

                    // Simpan dengan encoding UTF-8 BOM agar Excel langsung terbaca dengan benar
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    UI.TampilkanToast(FindForm(), "Laporan berhasil diekspor.");

                    Notif.Tampil(FindForm(), "Ekspor Berhasil",
                        "Laporan disimpan di:\n" + dlg.FileName, NotifType.Sukses);
                }
                catch (Exception ex)
                {
                    Notif.Tampil(FindForm(), "Gagal Mengekspor", ex.Message, NotifType.Error);
                }
                }
            }
            finally
            {
                sedangProses = false;
                if (!IsDisposed) btnEkspor.Enabled = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                fBoldCell.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}