using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public partial class Form1 : Form
    {
        private readonly Color bg = Color.FromArgb(235, 245, 237);
        private readonly Color green = Color.FromArgb(18, 88, 62);
        private readonly Color blue = Color.FromArgb(48, 99, 175);
        private readonly Color textDark = Color.FromArgb(43, 57, 50);
        private readonly Color textMuted = Color.FromArgb(112, 126, 118);
        private readonly Color greenStatus = Color.FromArgb(35, 139, 91);
        private readonly Color orangeStatus = Color.FromArgb(225, 139, 32);
        private readonly Color redStatus = Color.FromArgb(199, 59, 59);
        private readonly Color cardBorder = Color.FromArgb(220, 230, 224);
        private readonly Color inputBorder = Color.FromArgb(200, 210, 222);

        private readonly Font fBold = new Font("Segoe UI", 9F, FontStyle.Bold);

        // Format tampilan angka: koma sebagai pemisah desimal (12,5)
        private static readonly CultureInfo Indo = new CultureInfo("id-ID");

        private Label lblHistoryHeading, lblLegend, lblHint, lblEmpty, lblUnit;
        private Label icoCap, icoDist, icoStat, icoAlarm;
        private RoundedPanel boxDistance;
        private LevelBar pnlBar;
        private Timer tmrBar;
        private Timer tmrAngka;
        private Timer tmrPulseStatus;
        private double barNow, barTarget;
        private double kapasitasTampil, kapasitasAwal, kapasitasTarget;
        private double jarakTampil, jarakAwal, jarakTarget;
        private int frameAngka;
        private float fasePulseStatus;
        private Button btnRefreshHistory;

        // BARU: pemilihan tempat sampah
        private ComboBox cmbBin;
        private Label lblPilihBin;
        private List<TempatSampah> daftarBin = new List<TempatSampah>();
        private List<Pembacaan> riwayatCache = new List<Pembacaan>();
        private bool sedangMuatBin = false;
        private bool sedangProses = false;
        private readonly string namaUser;
        private readonly UserRole peran;

        public Form1() : this(UserRole.Operator, "Admin") { }

        public Form1(UserRole peran) : this(peran, "Admin") { }

        public Form1(UserRole peran, string namaUser)
        {
            this.peran = peran;
            this.namaUser = string.IsNullOrWhiteSpace(namaUser) ? "Admin" : namaUser;
            InitializeComponent();

            ConfigureWindow();
            ConfigureHistoryTable();
            CreateExtraControls();
            StyleOnce();
            AktifkanAksiUtama();

            Resize += (s, e) => ApplyDashboardLayout();

            ApplyDashboardLayout();
            SetInitialDisplay();
        }

        // ===================================================
        //  SETUP (sekali saja)
        // ===================================================
        private void ConfigureWindow()
        {
            Text = "Smart Trash Bin Monitoring System";
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = bg;
            Font = new Font("Segoe UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            AutoScroll = false;

            // Header sudah disediakan FormMain, jadi yang di sini disembunyikan.
            pnlHeader.Visible = false;
            prgCapacity.Visible = false; // diganti LevelBar
        }

        private void ConfigureHistoryTable()
        {
            dgvHistory.Columns.Clear();
            dgvHistory.Columns.Add("colTime", "Waktu");
            dgvHistory.Columns.Add("colLokasi", "Lokasi");          // BARU
            dgvHistory.Columns.Add("colDistance", "Jarak Sensor");
            dgvHistory.Columns.Add("colCapacity", "Kapasitas");
            dgvHistory.Columns.Add("colStatus", "Status");
            dgvHistory.Columns.Add("colAlarm", "Alarm");
            dgvHistory.Columns.Add(new DataGridViewButtonColumn
            {
                Name = "colEdit",
                HeaderText = "Ubah",
                Text = "Ubah",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            dgvHistory.Columns.Add(new DataGridViewButtonColumn
            {
                Name = "colDelete",
                HeaderText = "Hapus",
                Text = "Hapus",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            dgvHistory.AllowUserToAddRows = false;
            dgvHistory.AllowUserToResizeRows = false;
            dgvHistory.AllowUserToOrderColumns = false;
            dgvHistory.ReadOnly = true;
            dgvHistory.MultiSelect = false;
            dgvHistory.RowHeadersVisible = false;
            dgvHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistory.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

            dgvHistory.Columns["colTime"].FillWeight = 24;
            dgvHistory.Columns["colLokasi"].FillWeight = 26;
            dgvHistory.Columns["colDistance"].FillWeight = 14;
            dgvHistory.Columns["colCapacity"].FillWeight = 14;
            dgvHistory.Columns["colStatus"].FillWeight = 16;
            dgvHistory.Columns["colAlarm"].FillWeight = 10;
            dgvHistory.Columns["colEdit"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvHistory.Columns["colEdit"].Width = 72;
            dgvHistory.Columns["colEdit"].DefaultCellStyle.BackColor = UI.Tint(blue, 88);
            dgvHistory.Columns["colEdit"].DefaultCellStyle.ForeColor = blue;
            dgvHistory.Columns["colEdit"].DefaultCellStyle.SelectionBackColor = UI.Tint(blue, 82);
            dgvHistory.Columns["colEdit"].DefaultCellStyle.SelectionForeColor = blue;
            dgvHistory.Columns["colDelete"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvHistory.Columns["colDelete"].Width = 72;
            dgvHistory.Columns["colDelete"].DefaultCellStyle.BackColor = UI.Tint(redStatus, 88);
            dgvHistory.Columns["colDelete"].DefaultCellStyle.ForeColor = redStatus;
            dgvHistory.Columns["colDelete"].DefaultCellStyle.SelectionBackColor = UI.Tint(redStatus, 82);
            dgvHistory.Columns["colDelete"].DefaultCellStyle.SelectionForeColor = redStatus;

            dgvHistory.BackgroundColor = Color.White;
            dgvHistory.BorderStyle = BorderStyle.None;
            dgvHistory.EnableHeadersVisualStyles = false;
            dgvHistory.GridColor = Color.FromArgb(231, 236, 232);

            dgvHistory.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgvHistory.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvHistory.ColumnHeadersHeight = 38;
            dgvHistory.ColumnHeadersDefaultCellStyle.BackColor = green;
            dgvHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvHistory.ColumnHeadersDefaultCellStyle.SelectionBackColor = green;
            dgvHistory.ColumnHeadersDefaultCellStyle.Font = fBold;
            dgvHistory.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);

            dgvHistory.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgvHistory.DefaultCellStyle.ForeColor = textDark;
            dgvHistory.DefaultCellStyle.BackColor = Color.White;
            dgvHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(222, 240, 230);
            dgvHistory.DefaultCellStyle.SelectionForeColor = textDark;
            dgvHistory.DefaultCellStyle.Padding = new Padding(10, 0, 0, 0);
            dgvHistory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 248);
            dgvHistory.RowTemplate.Height = 38;
            dgvHistory.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            dgvHistory.CellPainting += DgvHistory_CellPainting;
            dgvHistory.CellMouseMove += DgvHistory_CellMouseMove;
        }

        private void DgvHistory_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            string kol = dgvHistory.Columns[e.ColumnIndex].Name;
            if (kol != "colEdit" && kol != "colDelete") return;

            e.Handled = true;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background |
                                  DataGridViewPaintParts.Border |
                                  DataGridViewPaintParts.SelectionBackground);

            bool isEdit = kol == "colEdit";
            Color warnaTeks = isEdit ? blue : redStatus;
            Color warnaLatar = UI.Tint(warnaTeks, 88);
            string teks = isEdit ? "Ubah" : "Hapus";

            Rectangle r = Rectangle.Inflate(e.CellBounds, -6, -6);
            if (r.Width < 10 || r.Height < 10) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath p = UI.RoundRect(r, 8))
            using (SolidBrush br = new SolidBrush(warnaLatar))
                g.FillPath(br, p);

            using (SolidBrush tb = new SolidBrush(warnaTeks))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                g.DrawString(teks, fBold, tb, r, sf);
        }

        private void DgvHistory_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            bool tangan = e.RowIndex >= 0 && e.ColumnIndex >= 0 &&
                          (dgvHistory.Columns[e.ColumnIndex].Name == "colEdit" ||
                           dgvHistory.Columns[e.ColumnIndex].Name == "colDelete");
            dgvHistory.Cursor = tangan ? Cursors.Hand : Cursors.Default;
        }

        private void CreateExtraControls()
        {
            lblHistoryHeading = new Label
            {
                Text = "Riwayat Monitoring",
                AutoSize = true,
                ForeColor = textDark,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold)
            };
            Controls.Add(lblHistoryHeading);

            lblLegend = new Label
            {
                Text = "Hampir penuh ≥ 70%   •   Penuh ≥ 90%",
                AutoSize = true,
                ForeColor = textMuted,
                Font = new Font("Segoe UI", 9F)
            };
            Controls.Add(lblLegend);

            pnlBar = new LevelBar { Height = 18 };
            pnlBar.Warna = greenStatus;
            Controls.Add(pnlBar);

            // ----- BARU: pilih tempat sampah -----
            lblPilihBin = new Label
            {
                Text = "Pilih tempat sampah",
                AutoSize = true,
                ForeColor = textMuted,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            };
            pnlSimulation.Controls.Add(lblPilihBin);

            cmbBin = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10.5F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = textDark
            };
            cmbBin.SelectedIndexChanged += (s, e) =>
            {
                if (sedangMuatBin) return;
                UpdateHintBin();
                TampilkanTerakhirBinTerpilih();
            };
            pnlSimulation.Controls.Add(cmbBin);

            lblHint = new Label
            {
                Text = "Jarak sensor (0 – 40 cm, boleh desimal)",
                AutoSize = true,
                ForeColor = textMuted,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F)
            };
            pnlSimulation.Controls.Add(lblHint);

            // Kotak input membulat + satuan "cm"
            boxDistance = new RoundedPanel { Radius = 10, Border = inputBorder, Cursor = Cursors.IBeam };
            boxDistance.Click += (s, e) => txtDistance.Focus();
            pnlSimulation.Controls.Add(boxDistance);
            boxDistance.Controls.Add(txtDistance);

            lblUnit = new Label
            {
                Text = "cm",
                AutoSize = true,
                ForeColor = textMuted,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10F)
            };
            boxDistance.Controls.Add(lblUnit);

            txtDistance.GotFocus += (s, e) => { boxDistance.Border = green; boxDistance.Invalidate(); };
            txtDistance.LostFocus += (s, e) => { boxDistance.Border = inputBorder; boxDistance.Invalidate(); };

            lblEmpty = new Label
            {
                Text = "Belum ada riwayat. Jalankan simulasi untuk menambah data.",
                ForeColor = textMuted,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10F)
            };
            dgvHistory.Controls.Add(lblEmpty);

            icoCap = MakeIcon(pnlCapacity, "\uE74D", green);
            icoDist = MakeIcon(pnlDistance, "\uE707", blue);
            icoStat = MakeIcon(pnlStatus, "\uE946", orangeStatus);
            icoAlarm = MakeIcon(pnlAlarm, "\uE7BA", greenStatus);

            btnRefreshHistory = new Button
            {
                Text = "Refresh",
                Enabled = true,
                Visible = true
            };
            StyleButton(btnRefreshHistory, Color.White, green, green);
            btnRefreshHistory.Click += (s, e) =>
            {
                MuatTempatSampah();
                MuatRiwayat();
                UI.TampilkanToast(Pemilik, "Monitoring berhasil diperbarui.");
            };
            Controls.Add(btnRefreshHistory);

            Controls.Add(btnClearHistory);
            btnClearHistory.Enabled = true;
            btnClearHistory.Visible = true;
            btnClearHistory.BringToFront();

            tmrBar = new Timer { Interval = 15 };
            tmrBar.Tick += (s, e) =>
            {
                double diff = barTarget - barNow;
                bool barSelesai = Math.Abs(diff) < 0.5;
                if (barSelesai)
                {
                    barNow = barTarget;
                    pnlBar.FaseShimmer = Math.Min(1f, pnlBar.FaseShimmer + 0.035f);
                    if (pnlBar.FaseShimmer >= 1f) tmrBar.Stop();
                }
                else
                {
                    barNow += diff * 0.18;
                    pnlBar.FaseShimmer = Math.Min(1f, pnlBar.FaseShimmer + 0.035f);
                }
                pnlBar.Nilai = barNow;
                pnlBar.Kapasitas = barNow;
            };

            tmrAngka = new Timer { Interval = 16 };
            tmrAngka.Tick += TimerAngka_Tick;
            tmrPulseStatus = new Timer { Interval = 35 };
            tmrPulseStatus.Tick += (s, e) =>
            {
                fasePulseStatus += 0.035f;
                if (fasePulseStatus >= 1f) fasePulseStatus = 0f;
                lblStatusValue.Invalidate();
                lblAlarmValue.Invalidate();
            };

            // Hanya angka dan satu pemisah desimal. Titik otomatis menjadi koma.
            txtDistance.KeyPress += (s, e) =>
            {
                if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar)) return;

                if (e.KeyChar == ',' || e.KeyChar == '.')
                {
                    bool sudahAdaKoma = txtDistance.Text.Contains(",");
                    bool menimpaKoma = txtDistance.SelectedText.Contains(",");
                    if (sudahAdaKoma && !menimpaKoma)
                    {
                        e.Handled = true;
                        return;
                    }
                    e.KeyChar = ',';
                    return;
                }

                e.Handled = true;
            };
            txtDistance.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnSimulate.PerformClick();
                }
            };
        }

        private Label MakeIcon(Panel parent, string glyph, Color warna)
        {
            Label l = new Label
            {
                Text = glyph,
                Font = new Font(UI.IconFont, 14F),
                ForeColor = warna,
                BackColor = UI.Tint(warna),
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(34, 34)
            };
            UI.Lingkaran(l);
            parent.Controls.Add(l);
            return l;
        }

        private void StyleOnce()
        {
            StylePanel(pnlCapacity, green);
            StylePanel(pnlDistance, blue);
            StylePanel(pnlStatus, orangeStatus);
            StylePanel(pnlSimulation, Color.Empty);
            StylePanel(pnlAlarm, Color.Empty);

            foreach (Label l in new[] { lblCapacityTitle, lblDistanceTitle, lblStatusTitle })
            {
                l.AutoSize = true;
                l.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                l.ForeColor = textMuted;
                l.BackColor = Color.White;
            }
            lblCapacityTitle.Text = "KAPASITAS SAMPAH";
            lblDistanceTitle.Text = "JARAK SENSOR";
            lblStatusTitle.Text = "STATUS TEMPAT SAMPAH";

            foreach (Label l in new[] { lblCapacityValue, lblDistanceValue })
            {
                l.AutoSize = false;
                l.Font = new Font("Consolas", 23F, FontStyle.Bold);
                l.TextAlign = ContentAlignment.MiddleRight;
                l.BackColor = Color.White;
            }
            lblCapacityValue.ForeColor = green;
            lblDistanceValue.ForeColor = blue;

            lblStatusValue.AutoSize = false;
            lblStatusValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblStatusValue.TextAlign = ContentAlignment.MiddleCenter;
            lblStatusValue.Paint += BadgeStatus_Paint;
            lblAlarmValue.Paint += BadgeStatus_Paint;
            UI.Bulatkan(lblStatusValue, 12);

            lblLevelTitle.AutoSize = true;
            lblLevelTitle.Text = "Tingkat Kepenuhan";
            lblLevelTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblLevelTitle.ForeColor = textDark;
            lblLevelTitle.BackColor = bg;
            lblHistoryHeading.BackColor = bg;
            lblLegend.BackColor = bg;

            foreach (Label l in new[] { lblSimulationTitle, lblAlarmTitle })
            {
                l.AutoSize = true;
                l.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
                l.ForeColor = textDark;
                l.BackColor = Color.White;
            }
            lblSimulationTitle.Text = "Simulasi Sensor";
            lblAlarmTitle.Text = "Status Alarm";

            txtDistance.Font = new Font("Segoe UI", 11F);
            txtDistance.BorderStyle = BorderStyle.None;
            txtDistance.BackColor = Color.White;
            txtDistance.ForeColor = textDark;
            txtDistance.MaxLength = 5; // contoh: 40,0
            UI.SetPlaceholder(txtDistance, "contoh: 12,5");

            lblAlarmValue.AutoSize = false;
            lblAlarmValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblAlarmValue.TextAlign = ContentAlignment.MiddleCenter;
            UI.Bulatkan(lblAlarmValue, 12);

            lblAlarmInfo.AutoSize = false;
            lblAlarmInfo.Font = new Font("Segoe UI", 9.5F);
            lblAlarmInfo.ForeColor = textMuted;
            lblAlarmInfo.BackColor = Color.White;
            lblAlarmInfo.TextAlign = ContentAlignment.TopLeft;

            StyleButton(btnSimulate, green, Color.White, null);
            StyleButton(btnReset, Color.FromArgb(231, 237, 233), textDark, null);
            StyleButton(btnClearHistory, Color.White, redStatus, redStatus);
            btnClearHistory.Text = "Hapus Riwayat";
        }

        private void StylePanel(Panel panel, Color accent)
        {
            panel.BackColor = Color.White;
            panel.BorderStyle = BorderStyle.None;
            panel.Tag = accent;
            panel.Paint += DrawCard;
        }

        private void DrawCard(object sender, PaintEventArgs e)
        {
            Panel p = sender as Panel;
            if (p == null) return;

            using (Pen pen = new Pen(cardBorder, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);

            if (p.Tag is Color && (Color)p.Tag != Color.Empty)
            {
                using (SolidBrush br = new SolidBrush((Color)p.Tag))
                    e.Graphics.FillRectangle(br, 0, 0, 5, p.Height);
            }
        }

        private void StyleButton(Button b, Color back, Color fore, Color? border)
        {
            b.Enabled = true;
            b.Visible = true;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            UI.Bulatkan(b, 10, border);
        }

        // ===================================================
        //  LAYOUT (hanya posisi & ukuran)
        // ===================================================
        private void AktifkanAksiUtama()
        {
            // Hanya Admin boleh jalankan simulasi dan hapus riwayat
            bool isAdmin = Auth.Bisa(peran, Izin.JalankanSimulasi) && Auth.Bisa(peran, Izin.HapusRiwayat);

            btnSimulate.Enabled = isAdmin;
            btnSimulate.Visible = isAdmin;
            btnReset.Enabled = isAdmin;
            btnReset.Visible = isAdmin;
            btnClearHistory.Enabled = isAdmin;
            btnClearHistory.Visible = isAdmin;
            btnRefreshHistory.Enabled = true;
            btnRefreshHistory.Visible = true;
            dgvHistory.Columns["colEdit"].Visible = isAdmin;
            dgvHistory.Columns["colDelete"].Visible = isAdmin;
            pnlSimulation.Enabled = isAdmin;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ApplyDashboardLayout();
            MuatUlangData();
        }

        public void MuatUlangData()
        {
            if (IsDisposed) return;
            MuatTempatSampah();
            MuatRiwayat();
        }

        private void BersihkanResource()
        {
            if (tmrBar != null)
            {
                tmrBar.Stop();
                tmrBar.Dispose();
                tmrBar = null;
            }
            if (tmrAngka != null) { tmrAngka.Stop(); tmrAngka.Dispose(); tmrAngka = null; }
            if (tmrPulseStatus != null) { tmrPulseStatus.Stop(); tmrPulseStatus.Dispose(); tmrPulseStatus = null; }
            fBold.Dispose();
        }

        // ===================================================
        //  TEMPAT SAMPAH TERPILIH (BARU)
        // ===================================================
        private void MuatTempatSampah()
        {
            TempatSampah lama = BinTerpilih();
            int idLama = lama != null ? lama.BinID : 0;

            sedangMuatBin = true;
            try
            {
                daftarBin = DataStore.Tong.FindAll(t => t.Aktif); // hanya bin aktif
                cmbBin.Items.Clear();
                foreach (TempatSampah t in daftarBin)
                    cmbBin.Items.Add(t.Kode + " - " + t.NamaLokasi);

                int pilih = daftarBin.FindIndex(t => t.BinID == idLama);
                if (pilih < 0 && cmbBin.Items.Count > 0) pilih = 0;
                cmbBin.SelectedIndex = pilih; // -1 jika kosong
            }
            finally
            {
                sedangMuatBin = false;
            }

            UpdateHintBin();
        }

        private TempatSampah BinTerpilih()
        {
            if (cmbBin == null) return null;
            int i = cmbBin.SelectedIndex;
            return (i >= 0 && i < daftarBin.Count) ? daftarBin[i] : null;
        }

        private void UpdateHintBin()
        {
            TempatSampah bin = BinTerpilih();
            int tinggi = bin != null && bin.TinggiCm > 0 ? bin.TinggiCm : 40;
            lblHint.Text = bin == null
                ? "Belum ada tempat sampah aktif"
                : "Jarak sensor (0 – " + tinggi + " cm, boleh desimal)";
        }

        private void TampilkanTerakhirBinTerpilih()
        {
            TempatSampah bin = BinTerpilih();

            if (bin == null)
            {
                if (riwayatCache.Count > 0) TampilkanPembacaan(riwayatCache[0]);
                return;
            }

            Pembacaan p = riwayatCache.Find(x => x.BinID == bin.BinID); // cache sudah urut terbaru
            if (p != null)
            {
                TampilkanPembacaan(p);
            }
            else
            {
                TampilkanAngka(0, bin.TinggiCm);
                lblStatusValue.Text = "NORMAL";
                UpdateStatusDisplay("NORMAL", false, 0);
            }
        }

        private static string LokasiTeks(Pembacaan p)
        {
            if (string.IsNullOrEmpty(p.KodeTong) || p.KodeTong == "-") return "-";
            return p.KodeTong + " - " + p.NamaLokasi;
        }

        private void MuatRiwayat()
        {
            riwayatCache = DataStore.Riwayat;
            dgvHistory.Rows.Clear();

            foreach (Pembacaan pembacaan in riwayatCache)
            {
                int index = dgvHistory.Rows.Add(
                    pembacaan.Waktu.ToString("dd/MM/yyyy HH:mm:ss"),
                    LokasiTeks(pembacaan),
                    FormatJarak(pembacaan.JarakCm),
                    FormatKapasitas(pembacaan.Kapasitas),
                    pembacaan.StatusText,
                    pembacaan.Alarm ? "AKTIF" : "MATI",
                    "Ubah",
                    "Hapus");
                dgvHistory.Rows[index].Tag = pembacaan;
                WarnaiBarisRiwayat(dgvHistory.Rows[index], pembacaan);
            }

            dgvHistory.ClearSelection();
            lblEmpty.Visible = riwayatCache.Count == 0;
            if (riwayatCache.Count > 0 && dgvHistory.Rows.Count > 0)
            {
                try { dgvHistory.FirstDisplayedScrollingRowIndex = 0; }
                catch (InvalidOperationException) { }
            }

            TampilkanTerakhirBinTerpilih();
        }

        private static string FormatJarak(double jarakCm)
        {
            return jarakCm.ToString("0.0", Indo) + " cm";
        }

        private static string FormatKapasitas(double kapasitas)
        {
            return kapasitas.ToString("F1", Indo) + "%";
        }

        private void TampilkanAngka(double kapasitas, double jarak)
        {
            kapasitasTarget = Math.Max(0, Math.Min(100, kapasitas));
            jarakTarget = jarak;
            if (UI.ReducedMotion || tmrAngka == null)
            {
                kapasitasTampil = kapasitasTarget;
                jarakTampil = jarakTarget;
                lblCapacityValue.Text = FormatKapasitas(kapasitasTampil);
                lblDistanceValue.Text = FormatJarak(jarakTampil);
                return;
            }
            kapasitasAwal = kapasitasTampil;
            jarakAwal = jarakTampil;
            frameAngka = 0;
            tmrAngka.Start();
        }

        private void TimerAngka_Tick(object sender, EventArgs e)
        {
            frameAngka += tmrAngka.Interval;
            double t = Math.Min(1, frameAngka / 360.0);
            double eased = 1 - Math.Pow(1 - t, 3);
            kapasitasTampil = kapasitasAwal + (kapasitasTarget - kapasitasAwal) * eased;
            jarakTampil = jarakAwal + (jarakTarget - jarakAwal) * eased;
            lblCapacityValue.Text = FormatKapasitas(kapasitasTampil);
            lblDistanceValue.Text = FormatJarak(jarakTampil);
            if (t >= 1) tmrAngka.Stop();
        }

        private void WarnaiBarisRiwayat(DataGridViewRow row, Pembacaan pembacaan)
        {
            row.Cells["colStatus"].Style.ForeColor = WarnaStatus(pembacaan.StatusText);
            row.Cells["colStatus"].Style.Font = fBold;
            row.Cells["colAlarm"].Style.ForeColor = pembacaan.Alarm ? redStatus : greenStatus;
            row.Cells["colAlarm"].Style.Font = fBold;
        }

        private void TampilkanPembacaan(Pembacaan pembacaan)
        {
            TampilkanAngka(pembacaan.Kapasitas, pembacaan.JarakCm);
            lblStatusValue.Text = pembacaan.StatusText;
            UpdateStatusDisplay(pembacaan.StatusText, pembacaan.Alarm, pembacaan.Kapasitas);
        }

        public void SesuaikanUkuranKonten()
        {
            ApplyDashboardLayout();
        }

        private void ApplyDashboardLayout()
        {
            // Margin halaman diatur di sini, tidak bergantung pada padding parent
            const int padX = 24, padTop = 20;
            int ox = padX, oy = padTop;
            int w = ClientSize.Width - padX * 2;
            if (w < 300) return;

            SuspendLayout();
            try
            {
                int gap = 16;

                // ----- Kartu informasi (tinggi 104) -----
                int cardH = 104;
                int cardW = (w - gap * 2) / 3;
                pnlCapacity.SetBounds(ox, oy, cardW, cardH);
                pnlDistance.SetBounds(ox + cardW + gap, oy, cardW, cardH);
                pnlStatus.SetBounds(ox + (cardW + gap) * 2, oy, w - (cardW + gap) * 2, cardH);

                // Ikon di pojok kanan atas (y 12..46), isi kartu mulai y >= 50
                lblCapacityTitle.Location = new Point(22, 14);
                lblCapacityValue.SetBounds(20, 42, cardW - 80, 52);
                icoCap.Location = new Point(cardW - 20 - 34, 12);

                lblDistanceTitle.Location = new Point(22, 14);
                lblDistanceValue.SetBounds(20, 42, cardW - 80, 52);
                icoDist.Location = new Point(cardW - 20 - 34, 12);

                lblStatusTitle.Location = new Point(22, 14);
                lblStatusValue.SetBounds(22, 54, pnlStatus.Width - 44, 38);
                icoStat.Location = new Point(pnlStatus.Width - 20 - 34, 12);

                // ----- Tingkat kepenuhan -----
                int levelY = oy + cardH + 14;
                lblLevelTitle.Location = new Point(ox, levelY);
                lblLegend.Location = new Point(ox + w - lblLegend.Width, levelY + 4);
                pnlBar.SetBounds(ox, levelY + 28, w, 18);

                // ----- Simulasi & alarm (tinggi 176) -----
                int panelY = levelY + 28 + 18 + 14;
                int panelH = 176;
                int areaW = w - gap;
                int simW = areaW / 2;
                int alarmW = areaW - simW;

                pnlSimulation.SetBounds(ox, panelY, simW, panelH);
                pnlAlarm.SetBounds(ox + simW + gap, panelY, alarmW, panelH);

                lblSimulationTitle.Location = new Point(20, 10);

                lblPilihBin.Location = new Point(20, 38);
                cmbBin.SetBounds(20, 58, Math.Min(Math.Max(140, simW - 40), 420), 30);

                lblHint.Location = new Point(20, 96);

                // Kotak input + tombol dihitung dari lebar panel agar tidak keluar layout
                int boxW = simW < 420 ? Math.Max(110, simW - 235) : 170;
                boxDistance.SetBounds(20, 118, boxW, 38);
                txtDistance.Width = Math.Max(40, boxW - 14 - 44);
                txtDistance.Location = new Point(14, (38 - txtDistance.Height) / 2);
                lblUnit.Location = new Point(boxW - 10 - lblUnit.Width, (38 - lblUnit.Height) / 2);

                int btnX = 20 + boxW + 10;
                int btnAvail = simW - 20 - btnX;          // sisa lebar sampai tepi kanan (margin 20)
                int resetW = simW < 420 ? 64 : 74, btnGap = 8;
                int simBtnW = Math.Max(90, btnAvail - resetW - btnGap);
                btnSimulate.Text = simBtnW < 130 ? "Simulasi" : "Jalankan Simulasi";
                btnSimulate.SetBounds(btnX, 118, simBtnW, 38);
                btnReset.SetBounds(btnSimulate.Right + btnGap, 118, resetW, 38);

                lblAlarmTitle.Location = new Point(20, 10);
                icoAlarm.Location = new Point(alarmW - 20 - 34, 10);
                lblAlarmValue.SetBounds(20, 58, alarmW - 40, 46);
                lblAlarmInfo.SetBounds(20, 114, alarmW - 40, 50);

                // ----- Aksi riwayat berada di samping judul -----
                int ty = panelY + panelH + 14;
                lblHistoryHeading.Location = new Point(ox, ty);

                int tinggiTombol = 30;
                int aksiX = ox + lblHistoryHeading.PreferredSize.Width + 14;
                btnRefreshHistory.SetBounds(aksiX, ty, 90, tinggiTombol);
                btnClearHistory.SetBounds(btnRefreshHistory.Right + 8, ty, 130, tinggiTombol);

                const int tinggiTabel = 360;
                int tableY = ty + 36;
                dgvHistory.SetBounds(ox, tableY, w, tinggiTabel);
                lblEmpty.SetBounds(0, dgvHistory.ColumnHeadersHeight + 16, dgvHistory.Width, 36);

                int parentH = Parent != null ? Parent.ClientSize.Height : 0;
                int targetH = Math.Max(parentH, dgvHistory.Bottom + 30);
                if (Height != targetH) Height = targetH;
            }
            finally
            {
                ResumeLayout(false);
            }
        }

        // ===================================================
        //  TAMPILAN STATUS
        // ===================================================
        private Color WarnaStatus(string status)
        {
            return status == "PENUH" ? redStatus :
                   status == "HAMPIR PENUH" ? orangeStatus :
                   greenStatus;
        }

        private void SetInitialDisplay()
        {
            kapasitasTampil = kapasitasAwal = kapasitasTarget = 0;
            jarakTampil = jarakAwal = jarakTarget = 40;
            lblCapacityValue.Text = FormatKapasitas(0);
            lblDistanceValue.Text = FormatJarak(40);
            lblStatusValue.Text = "NORMAL";
            UpdateStatusDisplay("NORMAL", false, 0);
            lblEmpty.Visible = dgvHistory.Rows.Count == 0;
        }

        private void UpdateStatusDisplay(string status, bool alarmAktif, double kapasitas)
        {
            Color warna = WarnaStatus(status);

            lblStatusValue.ForeColor = Color.White;
            lblStatusValue.BackColor = warna;
            icoStat.ForeColor = warna;
            icoStat.BackColor = UI.Tint(warna);

            Color warnaAlarm = alarmAktif ? redStatus : greenStatus;
            lblAlarmValue.Text = alarmAktif ? "ALARM AKTIF" : "ALARM MATI";
            lblAlarmValue.ForeColor = Color.White;
            lblAlarmValue.BackColor = warnaAlarm;
            icoAlarm.ForeColor = warnaAlarm;
            icoAlarm.BackColor = UI.Tint(warnaAlarm);

            lblAlarmInfo.Text = alarmAktif
                ? "Tempat sampah perlu segera diperiksa."
                : "Kapasitas masih dalam batas normal.";

            pnlBar.Warna = warna;
            pnlBar.Kapasitas = barNow;
            barTarget = Math.Max(0, Math.Min(100, kapasitas));
            if (UI.ReducedMotion)
            {
                barNow = barTarget;
                pnlBar.Nilai = barTarget;
            }
            else
            {
                pnlBar.FaseShimmer = 0f;
                tmrBar.Start();
            }

            if (!UI.ReducedMotion && (status == "NORMAL" || alarmAktif)) tmrPulseStatus.Start();
            else tmrPulseStatus.Stop();
            fasePulseStatus = 0f;
        }

        private void BadgeStatus_Paint(object sender, PaintEventArgs e)
        {
            if (UI.ReducedMotion || fasePulseStatus <= 0.02f) return;
            Label badge = sender as Label;
            if (badge == null || badge.Width < 8 || badge.Height < 8) return;
            bool alarmAktif = badge == lblAlarmValue && badge.Text == "ALARM AKTIF";
            bool normal = badge == lblStatusValue && badge.Text == "NORMAL";
            if (!alarmAktif && !normal) return;
            Color warna = alarmAktif ? redStatus : greenStatus;
            int alpha = (int)(125 * (1f - fasePulseStatus));
            int inset = 2 + (int)(fasePulseStatus * 4);
            Rectangle area = new Rectangle(inset, inset, badge.Width - inset * 2 - 1, badge.Height - inset * 2 - 1);
            if (area.Width <= 0 || area.Height <= 0) return;
            using (GraphicsPath path = UI.RoundRect(area, 10))
            using (Pen ring = new Pen(Color.FromArgb(alpha, warna), 2F))
                e.Graphics.DrawPath(ring, path);
        }

        // ===================================================
        //  EVENT
        // ===================================================
        private Control Pemilik
        {
            get { return TopLevelControl ?? (Control)this; }
        }

        private void btnSimulate_Click(object sender, EventArgs e)
        {
            if (sedangProses) return;

            // Wajib memilih tempat sampah
            TempatSampah bin = BinTerpilih();
            if (bin == null)
            {
                Notif.Tampil(Pemilik, "Pilih Tempat Sampah",
                    "Pilih tempat sampah terlebih dahulu. Jika daftar kosong, aktifkan atau tambah tempat sampah di menu Data Tempat Sampah.",
                    NotifType.Peringatan);
                cmbBin.Focus();
                return;
            }

            double tinggiTempatSampah = bin.TinggiCm > 0 ? bin.TinggiCm : 40.0;

            string rawText = txtDistance.Text.Trim();
            if (string.IsNullOrWhiteSpace(rawText))
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Jarak sensor wajib diisi, contoh: 12 atau 12,5.", NotifType.Peringatan);
                txtDistance.Focus();
                return;
            }

            // Terima "12,5" maupun "12.5"
            string teks = rawText.Replace(',', '.');
            double jarakSampah;
            if (!double.TryParse(teks, NumberStyles.Float, CultureInfo.InvariantCulture, out jarakSampah) ||
                double.IsNaN(jarakSampah) || double.IsInfinity(jarakSampah))
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Masukkan jarak dalam angka yang valid, contoh: 12 atau 12,5.", NotifType.Peringatan);
                txtDistance.Focus();
                return;
            }

            if (jarakSampah < 0 || jarakSampah > tinggiTempatSampah)
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Jarak harus antara 0 sampai " + tinggiTempatSampah.ToString("0.#", Indo) + " cm.",
                    NotifType.Peringatan);
                txtDistance.Focus();
                return;
            }

            jarakSampah = Math.Round(jarakSampah, 1);

            double kapasitas = (tinggiTempatSampah - jarakSampah)
                                   / tinggiTempatSampah * 100;

            string status;
            bool alarmAktif;

            if (kapasitas >= 90) { status = "PENUH"; alarmAktif = true; }
            else if (kapasitas >= 70) { status = "HAMPIR PENUH"; alarmAktif = true; }
            else { status = "NORMAL"; alarmAktif = false; }

            sedangProses = true;
            btnSimulate.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                DataStore.TambahRiwayat(DataStore.CompanyCode, bin.BinID, DateTime.Now,
                    jarakSampah, kapasitas, status, alarmAktif, namaUser);
                MuatRiwayat();
                UI.TampilkanToast(Pemilik, "Simulasi monitoring berhasil dijalankan.");
            }
            catch (Exception ex)
            {
                Notif.Tampil(Pemilik, "Error Database",
                    "Gagal menyimpan riwayat monitoring: " + ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProses = false;
                if (!IsDisposed)
                {
                    btnSimulate.Enabled = Auth.Bisa(peran, Izin.JalankanSimulasi) && Auth.Bisa(peran, Izin.HapusRiwayat);
                    Cursor = Cursors.Default;
                }
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtDistance.Clear();
            TampilkanTerakhirBinTerpilih();
            txtDistance.Focus();
            UI.TampilkanToast(Pemilik, "Tampilan monitoring direset.");
        }

        private void btnClearHistory_Click(object sender, EventArgs e)
        {
            if (sedangProses) return;

            if (dgvHistory.Rows.Count == 0)
            {
                Notif.Tampil(Pemilik, "Informasi",
                    "Riwayat masih kosong.", NotifType.Info);
                return;
            }

            bool ya = Notif.Konfirmasi(Pemilik, "Hapus Riwayat",
                "Apakah Anda yakin ingin menghapus seluruh riwayat monitoring? " +
                "Tindakan ini tidak dapat dibatalkan.",
                "Ya, Hapus", "Batal", NotifType.Peringatan);

            if (!ya) return;

            sedangProses = true;
            btnClearHistory.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                DataStore.HapusSemuaRiwayat();
                MuatRiwayat();
                Notif.Tampil(Pemilik, "Riwayat Dihapus",
                    "Seluruh riwayat monitoring berhasil dihapus.", NotifType.Sukses);
            }
            catch (Exception ex)
            {
                Notif.Tampil(Pemilik, "Error Database",
                    "Gagal menghapus riwayat monitoring: " + ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProses = false;
                if (!IsDisposed)
                {
                    btnClearHistory.Enabled = Auth.Bisa(peran, Izin.JalankanSimulasi) && Auth.Bisa(peran, Izin.HapusRiwayat);
                    Cursor = Cursors.Default;
                }
            }
        }

        private void dgvHistory_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (sedangProses || e.RowIndex < 0 || e.ColumnIndex < 0) return;

            Pembacaan pembacaan = dgvHistory.Rows[e.RowIndex].Tag as Pembacaan;
            if (pembacaan == null) return;

            string kolom = dgvHistory.Columns[e.ColumnIndex].Name;
            if (kolom == "colEdit")
                UbahRiwayat(pembacaan);
            else if (kolom == "colDelete")
                HapusRiwayat(pembacaan);
        }

        private void UbahRiwayat(Pembacaan pembacaan)
        {
            List<TempatSampah> semuaBin = DataStore.Tong.FindAll(t => !t.IsDeleted);

            using (FormEditPembacaan dialog = new FormEditPembacaan(pembacaan, semuaBin))
            {
                if (dialog.ShowDialog(Pemilik) != DialogResult.OK) return;

                sedangProses = true;
                Cursor = Cursors.WaitCursor;
                try
                {
                    DataStore.UbahRiwayat(dialog.Pembacaan);
                    MuatRiwayat();
                    Notif.Tampil(Pemilik, "Data Diperbarui",
                        "Perubahan pembacaan monitoring berhasil disimpan.", NotifType.Sukses);
                }
                catch (Exception ex)
                {
                    Notif.Tampil(Pemilik, "Error Database",
                        "Gagal mengubah riwayat monitoring: " + ex.Message, NotifType.Error);
                }
                finally
                {
                    sedangProses = false;
                    if (!IsDisposed) Cursor = Cursors.Default;
                }
            }
        }

        private void HapusRiwayat(Pembacaan pembacaan)
        {
            bool ya = Notif.Konfirmasi(Pemilik, "Hapus Pembacaan",
                "Hapus pembacaan tanggal " + pembacaan.Waktu.ToString("dd/MM/yyyy HH:mm:ss") + "?",
                "Ya, Hapus", "Batal", NotifType.Peringatan);
            if (!ya) return;

            sedangProses = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                DataStore.HapusRiwayat(pembacaan.LogID);
                MuatRiwayat();
                Notif.Tampil(Pemilik, "Data Dihapus",
                    "Pembacaan monitoring berhasil dihapus.", NotifType.Sukses);
            }
            catch (Exception ex)
            {
                Notif.Tampil(Pemilik, "Error Database",
                    "Gagal menghapus pembacaan monitoring: " + ex.Message, NotifType.Error);
            }
            finally
            {
                sedangProses = false;
                if (!IsDisposed) Cursor = Cursors.Default;
            }
        }
    }

    public class FormEditPembacaan : Form
    {
        private readonly ComboBox lokasi;
        private readonly DateTimePicker waktu;
        private readonly NumericUpDown jarak;
        private readonly NumericUpDown kapasitas;
        private readonly ComboBox status;
        private readonly CheckBox alarm;
        private readonly int logId;
        private readonly Button btnSimpan;
        private bool sedangSimpan = false;

        // Item untuk ComboBox lokasi
        private class BinItem
        {
            public TempatSampah Bin;
            public override string ToString()
            {
                return Bin.Kode + " - " + Bin.NamaLokasi + (Bin.Aktif ? "" : " (Nonaktif)");
            }
        }

        public Pembacaan Pembacaan
        {
            get
            {
                BinItem item = lokasi.SelectedItem as BinItem;
                return new Pembacaan
                {
                    LogID = logId,
                    BinID = item != null ? item.Bin.BinID : 0,
                    Waktu = waktu.Value,
                    JarakCm = (double)jarak.Value,
                    Kapasitas = (double)kapasitas.Value,
                    StatusText = Convert.ToString(status.SelectedItem),
                    Alarm = alarm.Checked
                };
            }
        }

        public FormEditPembacaan(Pembacaan pembacaan, List<TempatSampah> daftarBin)
        {
            if (pembacaan == null) pembacaan = new Pembacaan { Waktu = DateTime.Now, StatusText = "NORMAL" };
            if (daftarBin == null) daftarBin = new List<TempatSampah>();

            logId = pembacaan.LogID;
            Text = "Ubah Pembacaan Monitoring";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(380, 425);
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new Label { Text = "Lokasi tempat sampah", AutoSize = true, Location = new Point(24, 18) });
            lokasi = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Bounds = new Rectangle(24, 40, 332, 28)
            };
            lokasi.Items.Add("(Tidak ada lokasi)");
            int terpilih = 0;
            foreach (TempatSampah t in daftarBin)
            {
                int idx = lokasi.Items.Add(new BinItem { Bin = t });
                if (t.BinID == pembacaan.BinID) terpilih = idx;
            }
            lokasi.SelectedIndex = terpilih;
            Controls.Add(lokasi);

            Controls.Add(new Label { Text = "Waktu", AutoSize = true, Location = new Point(24, 78) });
            waktu = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm:ss",
                Bounds = new Rectangle(24, 100, 332, 28)
            };
            DateTime waktuAman = pembacaan.Waktu;
            if (waktuAman < waktu.MinDate) waktuAman = DateTime.Now;
            else if (waktuAman > waktu.MaxDate) waktuAman = waktu.MaxDate;
            waktu.Value = waktuAman;
            Controls.Add(waktu);

            Controls.Add(new Label { Text = "Jarak sensor (cm)", AutoSize = true, Location = new Point(24, 138) });
            jarak = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 500,
                DecimalPlaces = 1,
                Increment = 0.1M,
                Bounds = new Rectangle(24, 160, 150, 28),
                Value = (decimal)Math.Round(Math.Max(0, Math.Min(500, pembacaan.JarakCm)), 1)
            };
            Controls.Add(jarak);

            Controls.Add(new Label { Text = "Kapasitas (%)", AutoSize = true, Location = new Point(24, 198) });
            kapasitas = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 1,
                Increment = 0.1M,
                Bounds = new Rectangle(24, 220, 150, 28),
                Value = (decimal)Math.Round(Math.Max(0, Math.Min(100, pembacaan.Kapasitas)), 1)
            };
            Controls.Add(kapasitas);

            Controls.Add(new Label { Text = "Status", AutoSize = true, Location = new Point(24, 258) });
            status = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Bounds = new Rectangle(24, 280, 200, 28)
            };
            status.Items.AddRange(new object[] { "NORMAL", "HAMPIR PENUH", "PENUH" });
            string statusAwal = string.IsNullOrWhiteSpace(pembacaan.StatusText) ? "NORMAL" : pembacaan.StatusText.Trim();
            if (!status.Items.Contains(statusAwal)) status.Items.Add(statusAwal);
            status.SelectedItem = statusAwal;
            Controls.Add(status);

            alarm = new CheckBox
            {
                Text = "Alarm aktif",
                AutoSize = true,
                Location = new Point(24, 320),
                Checked = pembacaan.Alarm
            };
            Controls.Add(alarm);

            btnSimpan = new Button
            {
                Text = "Simpan",
                BackColor = Color.FromArgb(20, 91, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Bounds = new Rectangle(196, 370, 160, 36)
            };
            btnSimpan.FlatAppearance.BorderSize = 0;
            UI.Bulatkan(btnSimpan, 8);
            btnSimpan.Click += (s, e) => SimpanPerubahan();

            Button batal = new Button
            {
                Text = "Batal",
                DialogResult = DialogResult.Cancel,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(80, 95, 88),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Bounds = new Rectangle(24, 370, 150, 36)
            };
            batal.FlatAppearance.BorderSize = 0;
            UI.Bulatkan(batal, 8, Color.FromArgb(205, 215, 210));

            Controls.Add(btnSimpan);
            Controls.Add(batal);
            AcceptButton = btnSimpan;
            CancelButton = batal;
        }

        private void SimpanPerubahan()
        {
            if (sedangSimpan) return;

            if (status.SelectedItem == null || string.IsNullOrWhiteSpace(Convert.ToString(status.SelectedItem)))
            {
                Notif.Tampil(this, "Validasi Input", "Status pembacaan wajib dipilih.", NotifType.Peringatan);
                status.Focus();
                return;
            }

            BinItem item = lokasi.SelectedItem as BinItem;
            if (item != null && item.Bin != null && item.Bin.TinggiCm > 0 && (double)jarak.Value > item.Bin.TinggiCm)
            {
                Notif.Tampil(this, "Validasi Input",
                    "Jarak sensor (" + jarak.Value.ToString("0.0") + " cm) melebihi tinggi tong terpilih (" + item.Bin.TinggiCm + " cm).",
                    NotifType.Peringatan);
                jarak.Focus();
                return;
            }

            sedangSimpan = true;
            btnSimpan.Enabled = false;
            try
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            finally
            {
                sedangSimpan = false;
                if (!IsDisposed) btnSimpan.Enabled = true;
            }
        }
    }

    // Bar kepenuhan: track membulat, warna sesuai status, penanda 70% dan 90%
    public class LevelBar : Panel
    {
        private double nilai;
        private double kapasitas;
        private float faseShimmer;
        public Color Warna { get; set; } = Color.FromArgb(35, 139, 91);
        public double Kapasitas { get { return kapasitas; } set { kapasitas = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public float FaseShimmer { get { return faseShimmer; } set { faseShimmer = Math.Max(0, Math.Min(1, value)); Invalidate(); } }

        public double Nilai
        {
            get { return nilai; }
            set { nilai = value; Invalidate(); }
        }

        public LevelBar()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);

            int r = Height / 2;
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath p = UI.RoundRect(track, r))
            using (SolidBrush br = new SolidBrush(Color.FromArgb(214, 226, 219)))
                g.FillPath(br, p);

            int lebarIsi = 0;
            if (nilai > 0.5)
            {
                lebarIsi = Math.Max(Height, (int)(track.Width * nilai / 100.0));
                lebarIsi = Math.Min(track.Width, lebarIsi);
                using (GraphicsPath p = UI.RoundRect(new Rectangle(0, 0, lebarIsi, Height - 1), r))
                using (SolidBrush br = new SolidBrush(Warna))
                    g.FillPath(br, p);

                if (faseShimmer < 1f && lebarIsi > 8)
                {
                    using (GraphicsPath clip = UI.RoundRect(new Rectangle(0, 0, lebarIsi, Height - 1), r))
                    {
                        GraphicsState state = g.Save();
                        g.SetClip(clip);
                        int x = (int)(faseShimmer * (lebarIsi + 24)) - 24;
                        using (SolidBrush shine = new SolidBrush(Color.FromArgb(58, 255, 255, 255)))
                            g.FillRectangle(shine, x, 0, 12, Height);
                        using (SolidBrush softShine = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                            g.FillRectangle(softShine, x - 8, 0, 8, Height);
                        g.Restore(state);
                    }
                }
            }

            using (Pen tick = new Pen(Color.FromArgb(170, 255, 255, 255), 2))
            {
                int x70 = (int)(track.Width * 0.70);
                int x90 = (int)(track.Width * 0.90);
                g.DrawLine(tick, x70, 4, x70, Height - 5);
                g.DrawLine(tick, x90, 4, x90, Height - 5);
            }

            const int binWidth = 12, binHeight = 12;
            int binX = Math.Max(0, Width - binWidth - 3);
            int binY = Math.Max(1, (Height - binHeight) / 2);
            Rectangle binBody = new Rectangle(binX + 1, binY + 3, binWidth - 2, binHeight - 4);
            using (SolidBrush bodyBg = new SolidBrush(Color.White))
                g.FillRectangle(bodyBg, binBody);
            int tinggiIsi = (int)Math.Round((binBody.Height - 2) * kapasitas / 100.0);
            if (tinggiIsi > 0)
            {
                Rectangle isiTong = new Rectangle(binBody.X + 1, binBody.Bottom - 1 - tinggiIsi, binBody.Width - 2, tinggiIsi);
                using (SolidBrush isi = new SolidBrush(Warna)) g.FillRectangle(isi, isiTong);
            }
            using (Pen outline = new Pen(Color.FromArgb(20, 91, 59), 1.2F))
            {
                g.DrawRectangle(outline, binBody);
                g.DrawLine(outline, binX, binY + 2, binX + binWidth - 1, binY + 2);
                g.DrawLine(outline, binX + 3, binY, binX + binWidth - 4, binY);
            }
        }
    }
}
