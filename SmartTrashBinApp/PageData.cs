using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    // Halaman Data Tempat Sampah (CRUD)
    public class PageData : UserControl
    {
        private readonly string namaUser;
        private readonly UserRole peran;
        private readonly CultureInfo budaya = new CultureInfo("id-ID");

        private StatCard cTotal, cAktif, cNonaktif, cPenuh;
        private RoundedPanel boxCari, kartuTabel;
        private TextBox txtCari;
        private Button chipSemua, chipAktif, chipNonaktif, btnTambah, btnRefresh;
        private Label lblJumlah, lblKosong, lblAksesHanya;
        private DataGridView dgv;
        private string filterStatus = "Semua";
        private bool sedangProsesCrud = false;
        private readonly Timer timerChip = new Timer { Interval = 16 };
        private List<TempatSampah> cacheSemua = new List<TempatSampah>();
        private List<Pembacaan> cacheRiwayat = new List<Pembacaan>();

        public PageData(string namaUser, UserRole peran)
        {
            this.namaUser = namaUser;
            this.peran = peran;

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Tema.HijauMuda;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;
            AutoScroll = false;

            BuatKontrol();
            timerChip.Tick += TimerChip_Tick;
            Resize += (s, e) => Susun();
            Susun();
            Muat();
        }

        // ===================================================
        // MEMBUAT KONTROL
        // ===================================================
        private void BuatKontrol()
        {
            // Jika bukan Admin, tampilkan pesan akses terbatas
            if (!Auth.Bisa(peran, Izin.KelolaData))
            {
                lblAksesHanya = new Label
                {
                    Text = "⚠  Fitur ini hanya tersedia untuk Administrator.",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Tema.Merah,
                    BackColor = Color.FromArgb(255, 245, 245),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill
                };
                Controls.Add(lblAksesHanya);
                return;
            }

            cTotal = new StatCard { Judul = "Total Tempat Sampah", Ikon = "\uE74D", Warna = Tema.Hijau, Sorot = true };
            cAktif = new StatCard { Judul = "Aktif", Ikon = "\uE73E", Warna = Tema.HijauStatus };
            cNonaktif = new StatCard { Judul = "Nonaktif", Ikon = "\uE711", Warna = Tema.Abu };
            cPenuh = new StatCard { Judul = "Perlu Dikosongkan", Ikon = "\uE7BA", Warna = Tema.Oranye };
            Controls.AddRange(new Control[] { cTotal, cAktif, cNonaktif, cPenuh });

            // Kotak pencarian
            boxCari = new RoundedPanel { Radius = 10, Border = Color.FromArgb(200, 210, 222), Cursor = Cursors.IBeam };
            Label ikonCari = new Label
            {
                Text = "\uE721",
                Font = new Font(UI.IconFont, 13F),
                ForeColor = Tema.TeksRedup,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(4, 0, 38, 40),
                TextAlign = ContentAlignment.MiddleCenter
            };
            boxCari.Controls.Add(ikonCari);

            txtCari = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10.5F),
                BackColor = Color.White,
                ForeColor = Tema.TeksGelap
            };
            UI.SetPlaceholder(txtCari, "Cari kode atau lokasi...");
            txtCari.TextChanged += (s, e) => Muat(false);
            txtCari.GotFocus += (s, e) => { boxCari.Border = Tema.Hijau; boxCari.Invalidate(); };
            txtCari.LostFocus += (s, e) => { boxCari.Border = Color.FromArgb(200, 210, 222); boxCari.Invalidate(); };
            boxCari.Click += (s, e) => txtCari.Focus();
            boxCari.Controls.Add(txtCari);
            Controls.Add(boxCari);

            // Chip filter status
            chipSemua = BuatChip("Semua", "Semua", 84);
            chipAktif = BuatChip("Aktif", "Aktif", 84);
            chipNonaktif = BuatChip("Nonaktif", "Nonaktif", 100);
            GayaChip();

            lblJumlah = new Label
            {
                AutoSize = true,
                ForeColor = Tema.TeksRedup,
                BackColor = Tema.HijauMuda,
                Font = new Font("Segoe UI", 9F)
            };
            Controls.Add(lblJumlah);

            btnTambah = new Button
            {
                Text = "+    Tambah Data",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Tema.Hijau,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnTambah.FlatAppearance.BorderSize = 0;
            btnTambah.Click += (s, e) => Tambah();
            UI.Bulatkan(btnTambah, 10);
            Controls.Add(btnTambah);

            btnRefresh = new Button
            {
                Text = "Refresh",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = Tema.Hijau,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (s, e) => Muat();
            UI.Bulatkan(btnRefresh, 10, Tema.Hijau);
            Controls.Add(btnRefresh);

            // Tabel di dalam kartu
            kartuTabel = new RoundedPanel { Radius = 16 };
            dgv = new DataGridView();
            dgv.Columns.Add("colKode", "KODE");
            dgv.Columns.Add("colNama", "NAMA LOKASI");
            dgv.Columns.Add("colTinggi", "TINGGI TONG");
            dgv.Columns.Add("colStatus", "STATUS");
            dgv.Columns.Add("colUbah", "TERAKHIR DIUBAH");
            dgv.Columns.Add("colAksi", "AKSI");
            TabelGaya.Terapkan(dgv);
            dgv.RowTemplate.Height = 36;

            dgv.Columns["colKode"].FillWeight = 12;
            dgv.Columns["colNama"].FillWeight = 30;
            dgv.Columns["colTinggi"].FillWeight = 14;
            dgv.Columns["colTinggi"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["colTinggi"].DefaultCellStyle.Font = new Font("Consolas", 9.5F);
            dgv.Columns["colTinggi"].DefaultCellStyle.Padding = new Padding(6, 0, 14, 0);
            dgv.Columns["colStatus"].FillWeight = 17;
            dgv.Columns["colUbah"].FillWeight = 27;
            dgv.Columns["colAksi"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgv.Columns["colAksi"].Width = 110;
            dgv.Columns["colAksi"].SortMode = DataGridViewColumnSortMode.NotSortable;

            dgv.CellPainting += Dgv_CellPainting;
            dgv.CellMouseClick += Dgv_CellMouseClick;
            dgv.CellMouseMove += Dgv_CellMouseMove;
            dgv.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && dgv.Columns[e.ColumnIndex].Name != "colAksi")
                    Ubah(dgv.Rows[e.RowIndex].Tag as TempatSampah);
            };

            lblKosong = new Label
            {
                Text = "Tidak ada data yang cocok.\nKlik \"Tambah Data\" untuk menambah tempat sampah baru.",
                ForeColor = Tema.TeksRedup,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F)
            };
            dgv.Controls.Add(lblKosong);

            kartuTabel.Controls.Add(dgv);
            Controls.Add(kartuTabel);
        }

        private Button BuatChip(string teks, string nilai, int lebar)
        {
            Button b = new Button
            {
                Text = teks,
                Tag = nilai,
                Size = new Size(lebar, 40),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            UI.Bulatkan(b, 20, Tema.Hijau);
            b.Click += (s, e) =>
            {
                filterStatus = (string)b.Tag;
                GayaChip();
                Muat(false);
            };
            Controls.Add(b);
            return b;
        }

        private void GayaChip()
        {
            Button[] chips = { chipSemua, chipAktif, chipNonaktif };
            if (UI.ReducedMotion)
            {
                foreach (Button b in chips)
                {
                    bool aktif = (string)b.Tag == filterStatus;
                    b.BackColor = aktif ? Tema.Hijau : Color.White;
                    b.ForeColor = aktif ? Color.White : Tema.Hijau;
                }
                timerChip.Stop();
                return;
            }
            timerChip.Start();
        }

        private void TimerChip_Tick(object sender, EventArgs e)
        {
            bool masihBerjalan = false;
            foreach (Button b in new[] { chipSemua, chipAktif, chipNonaktif })
            {
                bool aktif = (string)b.Tag == filterStatus;
                Color targetLatar = aktif ? Tema.Hijau : Color.White;
                Color targetTeks = aktif ? Color.White : Tema.Hijau;
                b.BackColor = CampurWarna(b.BackColor, targetLatar, 0.24);
                b.ForeColor = CampurWarna(b.ForeColor, targetTeks, 0.24);
                if (b.BackColor != targetLatar || b.ForeColor != targetTeks) masihBerjalan = true;
            }
            if (!masihBerjalan) timerChip.Stop();
        }

        private static Color CampurWarna(Color awal, Color tujuan, double langkah)
        {
            return Color.FromArgb(
                Mendekat(awal.R, tujuan.R, langkah),
                Mendekat(awal.G, tujuan.G, langkah),
                Mendekat(awal.B, tujuan.B, langkah));
        }

        private static int Mendekat(int awal, int tujuan, double langkah)
        {
            int selisih = tujuan - awal;
            if (Math.Abs(selisih) <= 1) return tujuan;
            return awal + (int)Math.Round(selisih * langkah);
        }

        // ===================================================
        // LAYOUT
        // ===================================================
        public void SesuaikanUkuranKonten()
        {
            Susun();
        }

        private void Susun()
        {
            const int pad = 24, oy = 20, gap = 14;
            int ox = pad;
            int w = ClientSize.Width - pad * 2;
            if (w < 400) return;

            SuspendLayout();
            try
            {
                // Kartu statistik
                int cw = (w - gap * 3) / 4;
                cTotal.SetBounds(ox, oy, cw, 92);
                cAktif.SetBounds(ox + (cw + gap), oy, cw, 92);
                cNonaktif.SetBounds(ox + (cw + gap) * 2, oy, cw, 92);
                cPenuh.SetBounds(ox + (cw + gap) * 3, oy, w - (cw + gap) * 3, 92);

                // Toolbar (1 baris jika lebar >= 1060, 2 baris jika lebih sempit agar tidak tumpang-tindih)
                int ty = oy + 92 + gap;
                int cariW = w < 640 ? Math.Max(180, w - 300) : 300;
                boxCari.SetBounds(ox, ty, cariW, 40);
                txtCari.Width = Math.Max(80, cariW - 46 - 12);
                txtCari.Location = new Point(44, (40 - txtCari.Height) / 2);

                int x = ox + cariW + 16;
                chipSemua.Location = new Point(x, ty);
                chipAktif.Location = new Point(chipSemua.Right + 8, ty);
                chipNonaktif.Location = new Point(chipAktif.Right + 8, ty);

                int tabelY;
                if (w >= 1060)
                {
                    btnTambah.SetBounds(ox + w - 160, ty, 160, 40);
                    btnRefresh.SetBounds(btnTambah.Left - 12 - 100, ty, 100, 40);
                    lblJumlah.Location = new Point(
                        btnRefresh.Left - 16 - lblJumlah.Width, ty + (40 - lblJumlah.Height) / 2);
                    tabelY = ty + 40 + gap;
                }
                else
                {
                    int ty2 = ty + 40 + gap;
                    lblJumlah.Location = new Point(ox, ty2 + (40 - lblJumlah.Height) / 2);
                    btnTambah.SetBounds(ox + w - 160, ty2, 160, 40);
                    btnRefresh.SetBounds(btnTambah.Left - 12 - 100, ty2, 100, 40);
                    tabelY = ty2 + 40 + gap;
                }

                // Tabel (tinggi tetap 360px untuk DataGridView; kartuTabel 380px)
                const int tinggiDgv = 360;
                int tinggiKartuTabel = tinggiDgv + 20;
                kartuTabel.SetBounds(ox, tabelY, w, tinggiKartuTabel);
                dgv.SetBounds(10, 10, kartuTabel.Width - 20, tinggiDgv);
                lblKosong.SetBounds(0, dgv.ColumnHeadersHeight + 30, dgv.Width, 60);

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
        // DATA
        // ===================================================
        private void Muat(bool dariDatabase = true)
        {
            if (dariDatabase)
            {
                cacheSemua = DataStore.Tong.Where(t => !t.IsDeleted).ToList();
                cacheRiwayat = DataStore.Riwayat;
            }

            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();

            List<TempatSampah> semua = cacheSemua;
            List<TempatSampah> tampil = semua.Where(t =>
                (filterStatus == "Semua" ||
                 (filterStatus == "Aktif" && t.Aktif) ||
                 (filterStatus == "Nonaktif" && !t.Aktif)) &&
                (kata.Length == 0 ||
                 (t.Kode ?? "").ToLowerInvariant().Contains(kata) ||
                 (t.NamaLokasi ?? "").ToLowerInvariant().Contains(kata)))
                .OrderBy(t => t.Kode).ToList();

            dgv.Rows.Clear();
            foreach (TempatSampah t in tampil)
            {
                int i = dgv.Rows.Add(
                    t.Kode,
                    t.NamaLokasi,
                    t.TinggiCm + " cm",
                    t.Aktif ? "Aktif" : "Nonaktif",
                    t.LastUpdatedDate.ToString("dd MMM yyyy, HH:mm", budaya) + "  •  " + t.LastUpdatedBy,
                    "");
                dgv.Rows[i].Tag = t;
            }
            dgv.ClearSelection();
            lblKosong.Visible = tampil.Count == 0;

            // Statistik (dihitung dari cache tanpa query berulang)
            int aktif = semua.Count(t => t.Aktif);
            int perluKosong = 0;
            foreach (TempatSampah t in semua.Where(t => t.Aktif))
            {
                Pembacaan p = cacheRiwayat.FirstOrDefault(r => r.BinID == t.BinID);
                if (p != null && p.Kapasitas >= 70) perluKosong++;
            }

            cTotal.Nilai = semua.Count.ToString(); cTotal.Keterangan = "tempat sampah terdaftar";
            cAktif.Nilai = aktif.ToString(); cAktif.Keterangan = "sedang dipantau";
            cNonaktif.Nilai = (semua.Count - aktif).ToString(); cNonaktif.Keterangan = "tidak dipantau";
            cPenuh.Nilai = perluKosong.ToString(); cPenuh.Keterangan = "kapasitas ≥ 70%";
            foreach (StatCard c in new[] { cTotal, cAktif, cNonaktif, cPenuh }) c.Invalidate();

            lblJumlah.Text = "Menampilkan " + tampil.Count + " dari " + semua.Count + " data";
            Susun();
        }

        // ===================================================
        // CRUD (TERHUBUNG KE DATABASE)
        // ===================================================
        private void Tambah()
        {
            if (sedangProsesCrud) return;

            string nama; int tinggi; bool aktif;
            using (FormTempatSampah f = new FormTempatSampah(null))
            {
                if (f.Munculkan(FindForm()) != DialogResult.OK) return;
                nama = f.NamaLokasi; tinggi = f.TinggiCm; aktif = f.Aktif;
            }

            sedangProsesCrud = true;
            btnTambah.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                string kodeBaru = DataStore.BuatKode();
                DataStore.Tambah(kodeBaru, nama, tinggi, aktif ? 1 : 0, namaUser);
                Muat();
                Notif.Tampil(FindForm(), "Data Tersimpan", "Tempat sampah baru berhasil ditambahkan ke database.", NotifType.Sukses);
            }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                Notif.Tampil(FindForm(), "Data Duplikat",
                    "Kode atau data tempat sampah bentrok dengan data yang sudah ada di database.", NotifType.Peringatan);
            }
            catch (Exception ex)
            {
                Notif.Tampil(FindForm(), "Error Database",
                    "Gagal menambah data ke database: " + ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProsesCrud = false;
                if (!IsDisposed)
                {
                    btnTambah.Enabled = true;
                    Cursor = Cursors.Default;
                }
            }
        }

        private void Ubah(TempatSampah t)
        {
            if (t == null || sedangProsesCrud) return;

            using (FormTempatSampah f = new FormTempatSampah(t))
            {
                if (f.Munculkan(FindForm()) != DialogResult.OK) return;

                sedangProsesCrud = true;
                Cursor = Cursors.WaitCursor;
                try
                {
                    DataStore.Ubah(t.BinID, t.Kode, f.NamaLokasi, f.TinggiCm, f.Aktif ? 1 : 0, namaUser);
                    Muat();
                    Notif.Tampil(FindForm(), "Data Diperbarui", "Perubahan data berhasil disimpan ke database.", NotifType.Sukses);
                }
                catch (Exception ex)
                {
                    Notif.Tampil(FindForm(), "Error Database",
                        "Gagal mengubah data di database: " + ex.Message, NotifType.Error);
                }
                finally
                {
                    sedangProsesCrud = false;
                    if (!IsDisposed) Cursor = Cursors.Default;
                }
            }
        }

        private void Hapus(TempatSampah t)
        {
            if (t == null || sedangProsesCrud) return;

            bool ya = Notif.Konfirmasi(FindForm(), "Hapus Data",
                "Hapus \"" + t.NamaLokasi + "\" dari daftar? Data akan dihapus dari database.",
                "Ya, Hapus", "Batal", NotifType.Peringatan);
            if (!ya) return;

            sedangProsesCrud = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                DataStore.Hapus(t.BinID, namaUser);
                Muat();
                Notif.Tampil(FindForm(), "Data Dihapus", "Tempat sampah berhasil dihapus dari database.", NotifType.Sukses);
            }
            catch (Exception ex)
            {
                Notif.Tampil(FindForm(), "Error Database",
                    "Gagal menghapus data dari database: " + ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProsesCrud = false;
                if (!IsDisposed) Cursor = Cursors.Default;
            }
        }

        // ===================================================
        // TABEL: pil status + ikon aksi
        // ===================================================
        private static Rectangle AreaEdit(Rectangle sel)
        {
            return new Rectangle(sel.X + 14, sel.Y + (sel.Height - 28) / 2, 28, 28);
        }

        private static Rectangle AreaHapus(Rectangle sel)
        {
            return new Rectangle(sel.X + 50, sel.Y + (sel.Height - 28) / 2, 28, 28);
        }

        private void Dgv_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string kol = dgv.Columns[e.ColumnIndex].Name;
            if (kol != "colStatus" && kol != "colAksi") return;

            e.Handled = true;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                                  DataGridViewPaintParts.Border |
                                  DataGridViewPaintParts.SelectionBackground);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (kol == "colStatus")
            {
                string teks = Convert.ToString(e.Value);
                Pil.Gambar(g, e.CellBounds, teks, teks == "Aktif" ? Tema.HijauStatus : Tema.Abu);
            }
            else
            {
                GambarTombolIkon(g, AreaEdit(e.CellBounds), "\uE70F", Tema.Biru);
                GambarTombolIkon(g, AreaHapus(e.CellBounds), "\uE74D", Tema.Merah);
            }
        }

        private void GambarTombolIkon(Graphics g, Rectangle r, string glyph, Color warna)
        {
            using (GraphicsPath p = UI.RoundRect(r, 7))
            using (SolidBrush bg = new SolidBrush(UI.Tint(warna, 88)))
                g.FillPath(bg, p);

            using (Font f = new Font(UI.IconFont, 11F))
            using (SolidBrush b = new SolidBrush(warna))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                g.DrawString(glyph, f, b, new RectangleF(r.X, r.Y, r.Width, r.Height), sf);
        }

        private int HitIkon(DataGridViewCellMouseEventArgs e)
        {
            Rectangle sel = new Rectangle(0, 0, dgv.Columns[e.ColumnIndex].Width, dgv.Rows[e.RowIndex].Height);
            Point p = new Point(e.X, e.Y);
            if (AreaEdit(sel).Contains(p)) return 1;
            if (AreaHapus(sel).Contains(p)) return 2;
            return 0;
        }

        private void Dgv_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            bool tangan = e.RowIndex >= 0 && e.ColumnIndex >= 0 &&
                          dgv.Columns[e.ColumnIndex].Name == "colAksi" && HitIkon(e) > 0;
            dgv.Cursor = tangan ? Cursors.Hand : Cursors.Default;
        }

        private void Dgv_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dgv.Columns[e.ColumnIndex].Name != "colAksi") return;

            TempatSampah t = dgv.Rows[e.RowIndex].Tag as TempatSampah;
            int aksi = HitIkon(e);
            if (aksi == 1) Ubah(t);
            else if (aksi == 2) Hapus(t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timerChip.Stop();
                timerChip.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Popup tambah / ubah data
    public class FormTempatSampah : Form
    {
        public string NamaLokasi { get; private set; }
        public int TinggiCm { get; private set; }
        public bool Aktif { get; private set; }

        private readonly TempatSampah awal;
        private TextBox txtKode, txtNama, txtTinggi;
        private CheckBox chkAktif;
        private Label lblError;
        private Button btnSimpan;
        private Timer fade;
        private bool sedangSimpan = false;

        private readonly Color borderInput = Color.FromArgb(200, 210, 222);

        public FormTempatSampah(TempatSampah data)
        {
            awal = data;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.White;
            DoubleBuffered = true;
            Opacity = 0;
            MinimumSize = new Size(400, 350);
            ClientSize = new Size(500, 500);
            MaximizeBox = false;

            Panel pnlMain = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(28) };
            Controls.Add(pnlMain);

            pnlMain.Controls.Add(new Label
            {
                Text = data == null ? "Tambah Tempat Sampah" : "Ubah Tempat Sampah",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Tema.TeksGelap,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(0, 0, 400, 36)
            });
            pnlMain.Controls.Add(new Label
            {
                Text = "Lengkapi data lokasi tempat sampah di bawah ini.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Tema.TeksRedup,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(0, 36, 400, 24)
            });

            txtKode = new TextBox();
            txtNama = new TextBox();
            txtTinggi = new TextBox();
            BuatKolom(pnlMain, "Kode", txtKode, 70, true);
            BuatKolom(pnlMain, "Nama Lokasi", txtNama, 148, false);
            BuatKolom(pnlMain, "Tinggi Tong (cm)", txtTinggi, 226, false);

            txtKode.Text = data == null ? DataStore.BuatKode() : data.Kode;
            txtNama.Text = data == null ? "" : data.NamaLokasi;
            txtTinggi.Text = data == null ? "40" : data.TinggiCm.ToString();
            txtTinggi.MaxLength = 3;
            txtTinggi.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };

            chkAktif = new CheckBox
            {
                Text = "Tempat sampah aktif (dipantau)",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Tema.TeksGelap,
                BackColor = Color.White,
                AutoSize = false,
                Checked = data == null || data.Aktif,
                Bounds = new Rectangle(0, 310, 400, 28),
                Cursor = Cursors.Hand
            };
            pnlMain.Controls.Add(chkAktif);

            lblError = new Label
            {
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Tema.Merah,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(0, 342, 400, 32)
            };
            pnlMain.Controls.Add(lblError);

            btnSimpan = BuatTombol("Simpan", true, 160);
            btnSimpan.Location = new Point(240, 388);
            btnSimpan.Click += (s, e) => Simpan();
            pnlMain.Controls.Add(btnSimpan);

            Button btnBatal = BuatTombol("Batal", false, 110);
            btnBatal.Location = new Point(70, 388);
            btnBatal.DialogResult = DialogResult.Cancel;
            pnlMain.Controls.Add(btnBatal);

            AcceptButton = btnSimpan;
            CancelButton = btnBatal;
            ActiveControl = txtNama;

            using (GraphicsPath p = UI.RoundRect(new Rectangle(0, 0, Width, Height), 16))
                Region = new Region(p);
        }

        private void BuatKolom(Panel parent, string judul, TextBox tb, int y, bool readOnly)
        {
            parent.Controls.Add(new Label
            {
                Text = judul,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Tema.TeksGelap,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(0, y, 400, 22)
            });

            Color isi = readOnly ? Color.FromArgb(243, 246, 244) : Color.White;
            RoundedPanel box = new RoundedPanel
            {
                Radius = 10,
                Border = borderInput,
                Fill = isi,
                Bounds = new Rectangle(0, y + 24, 400, 42),
                Cursor = Cursors.IBeam
            };

            tb.BorderStyle = BorderStyle.None;
            tb.Font = new Font("Segoe UI", 11F);
            tb.BackColor = isi;
            tb.ForeColor = readOnly ? Tema.TeksRedup : Tema.TeksGelap;
            tb.ReadOnly = readOnly;
            tb.TabStop = !readOnly;
            tb.Width = 400 - 28;
            tb.Location = new Point(14, (42 - tb.Height) / 2);
            tb.GotFocus += (s, e) => { if (!readOnly) { box.Border = Tema.Hijau; box.Invalidate(); } };
            tb.LostFocus += (s, e) => { box.Border = borderInput; box.Invalidate(); };
            box.Click += (s, e) => tb.Focus();

            box.Controls.Add(tb);
            parent.Controls.Add(box);
        }

        private Button BuatTombol(string teks, bool utama, int lebar)
        {
            Button b = new Button
            {
                Text = teks,
                Size = new Size(lebar, 44),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false,
                BackColor = utama ? Tema.Hijau : Color.White,
                ForeColor = utama ? Color.White : Color.FromArgb(80, 95, 88)
            };
            b.FlatAppearance.BorderSize = 0;
            UI.Bulatkan(b, 10, utama ? (Color?)null : Color.FromArgb(205, 215, 210));
            return b;
        }

        private void TampilErrorValidasi(string pesan, Control fokus)
        {
            lblError.Text = "⚠  " + pesan;
            Notif.Tampil(this, "Validasi Input", pesan, NotifType.Peringatan);
            if (fokus != null) fokus.Focus();
        }

        private void Simpan()
        {
            if (sedangSimpan) return;
            lblError.Text = "";

            // Validasi Nama Lokasi
            string nama = txtNama.Text.Trim();
            if (string.IsNullOrWhiteSpace(nama))
            {
                TampilErrorValidasi("Nama lokasi tidak boleh kosong.", txtNama);
                return;
            }
            if (nama.Length < 3)
            {
                TampilErrorValidasi("Nama lokasi minimal 3 karakter.", txtNama);
                return;
            }
            if (nama.Length > 100)
            {
                TampilErrorValidasi("Nama lokasi maksimal 100 karakter.", txtNama);
                return;
            }
            if (DataStore.NamaTerpakai(nama, awal != null ? awal.Kode : null))
            {
                TampilErrorValidasi("Nama lokasi \"" + nama + "\" sudah digunakan.", txtNama);
                return;
            }

            // Validasi Tinggi Tong
            string tinggiTeks = txtTinggi.Text.Trim();
            if (string.IsNullOrWhiteSpace(tinggiTeks))
            {
                TampilErrorValidasi("Tinggi tong tidak boleh kosong.", txtTinggi);
                return;
            }

            int tinggi;
            if (!int.TryParse(tinggiTeks, out tinggi))
            {
                TampilErrorValidasi("Tinggi tong harus berupa angka (tanpa koma atau huruf).", txtTinggi);
                return;
            }

            if (tinggi <= 0)
            {
                TampilErrorValidasi("Tinggi tong harus positif (> 0 cm).", txtTinggi);
                return;
            }

            if (tinggi < 10 || tinggi > 500)
            {
                TampilErrorValidasi("Tinggi tong harus antara 10 – 500 cm.", txtTinggi);
                return;
            }

            sedangSimpan = true;
            btnSimpan.Enabled = false;
            try
            {
                NamaLokasi = nama;
                TinggiCm = tinggi;
                Aktif = chkAktif.Checked;
                DialogResult = DialogResult.OK;
                Close();
            }
            finally
            {
                sedangSimpan = false;
                if (!IsDisposed) btnSimpan.Enabled = true;
            }
        }

        public DialogResult Munculkan(IWin32Window pemilik)
        {
            Control c = pemilik as Control;
            if (c != null)
            {
                Control atas = c.TopLevelControl ?? c;
                Rectangle b = atas is Form ? atas.Bounds : atas.RectangleToScreen(atas.ClientRectangle);
                Location = new Point(b.X + (b.Width - Width) / 2, b.Y + (b.Height - Height) / 2);
            }
            else
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            }
            return pemilik != null ? ShowDialog(pemilik) : ShowDialog();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            fade = new Timer { Interval = 15 };
            fade.Tick += (s, ev) =>
            {
                Opacity += 0.15;
                if (Opacity >= 1) { Opacity = 1; fade.Stop(); }
            };
            fade.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && fade != null)
            {
                fade.Stop();
                fade.Dispose();
                fade = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Color.FromArgb(220, 228, 224), 1))
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }
}