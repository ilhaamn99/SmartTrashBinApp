using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Data.SqlClient;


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

        private Label lblHistoryHeading, lblLegend, lblHint, lblEmpty, lblUnit;
        private Label icoCap, icoDist, icoStat, icoAlarm;
        private RoundedPanel boxDistance;
        private LevelBar pnlBar;
        private Timer tmrBar;
        private double barNow, barTarget;
        private readonly UserRole peran;
        private Label lblAkses;

        public Form1() : this(UserRole.Operator) { }

        public Form1(UserRole peran)
        {
            this.peran = peran;
            InitializeComponent();

            ConfigureWindow();
            ConfigureHistoryTable();
            CreateExtraControls();
            StyleOnce();
            TerapkanHakAkses();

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
            AutoScroll = true;

            // Header sudah disediakan FormMain, jadi yang di sini disembunyikan.
            pnlHeader.Visible = false;
            prgCapacity.Visible = false; // diganti LevelBar
        }

        private void ConfigureHistoryTable()
        {
            dgvHistory.Columns.Clear();
            dgvHistory.Columns.Add("colTime", "Waktu");
            dgvHistory.Columns.Add("colDistance", "Jarak Sensor");
            dgvHistory.Columns.Add("colCapacity", "Kapasitas");
            dgvHistory.Columns.Add("colStatus", "Status");
            dgvHistory.Columns.Add("colAlarm", "Alarm");

            dgvHistory.AllowUserToAddRows = false;
            dgvHistory.AllowUserToResizeRows = false;
            dgvHistory.AllowUserToOrderColumns = false;
            dgvHistory.ReadOnly = true;
            dgvHistory.MultiSelect = false;
            dgvHistory.RowHeadersVisible = false;
            dgvHistory.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvHistory.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

            dgvHistory.Columns["colTime"].FillWeight = 32;
            dgvHistory.Columns["colDistance"].FillWeight = 18;
            dgvHistory.Columns["colCapacity"].FillWeight = 18;
            dgvHistory.Columns["colStatus"].FillWeight = 20;
            dgvHistory.Columns["colAlarm"].FillWeight = 12;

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
            dgvHistory.RowTemplate.Height = 34;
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

            lblHint = new Label
            {
                Text = "Jarak sensor (0 – 40 cm)",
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

            // Tombol hapus riwayat dipindah ke baris judul riwayat
            Controls.Add(btnClearHistory);
            btnClearHistory.BringToFront();

            tmrBar = new Timer { Interval = 15 };
            tmrBar.Tick += (s, e) =>
            {
                double diff = barTarget - barNow;
                if (Math.Abs(diff) < 0.5)
                {
                    barNow = barTarget;
                    tmrBar.Stop();
                }
                else
                {
                    barNow += diff * 0.18;
                }
                pnlBar.Nilai = barNow;
            };

            txtDistance.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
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
                l.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.BackColor = Color.White;
            }
            lblCapacityValue.ForeColor = green;
            lblDistanceValue.ForeColor = blue;

            lblStatusValue.AutoSize = false;
            lblStatusValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblStatusValue.TextAlign = ContentAlignment.MiddleCenter;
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
            txtDistance.MaxLength = 3;
            UI.SetPlaceholder(txtDistance, "contoh: 12");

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
        // Sesuaikan tampilan dengan hak akses peran yang login
        private void TerapkanHakAkses()
        {
            bool bolehHapus = Auth.Bisa(peran, Izin.HapusRiwayat);
            btnClearHistory.Visible = bolehHapus;

            if (!bolehHapus)
            {
                lblAkses = new Label
                {
                    Text = "Hapus riwayat hanya untuk Admin",
                    AutoSize = true,
                    ForeColor = textMuted,
                    BackColor = bg,
                    Font = new Font("Segoe UI", 9F, FontStyle.Italic)
                };
                Controls.Add(lblAkses);
            }

            pnlSimulation.Enabled = Auth.Bisa(peran, Izin.JalankanSimulasi);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ApplyDashboardLayout();
        }

        private void ApplyDashboardLayout()
        {
            if (AutoScrollPosition.Y != 0) AutoScrollPosition = Point.Empty;

            // Margin halaman diatur di sini, tidak bergantung pada padding parent
            const int padX = 24, padTop = 20, padBottom = 16;
            int ox = padX, oy = padTop;
            int w = ClientSize.Width - padX * 2;
            int h = ClientSize.Height;
            if (w < 300 || h < 200) return;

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

            // ----- Simulasi & alarm (tinggi 158) -----
            int panelY = levelY + 28 + 18 + 14;
            int panelH = 158;
            int areaW = w - gap;
            int simW = areaW / 2;
            int alarmW = areaW - simW;

            pnlSimulation.SetBounds(ox, panelY, simW, panelH);
            pnlAlarm.SetBounds(ox + simW + gap, panelY, alarmW, panelH);

            lblSimulationTitle.Location = new Point(20, 12);
            lblHint.Location = new Point(20, 40);

            boxDistance.SetBounds(20, 62, 220, 38);
            txtDistance.Width = 220 - 14 - 44;
            txtDistance.Location = new Point(14, (38 - txtDistance.Height) / 2);
            lblUnit.Location = new Point(220 - 14 - lblUnit.Width, (38 - lblUnit.Height) / 2);

            btnSimulate.SetBounds(20, 110, 170, 38);
            btnReset.SetBounds(202, 110, 90, 38);

            lblAlarmTitle.Location = new Point(20, 12);
            icoAlarm.Location = new Point(alarmW - 20 - 34, 10);
            lblAlarmValue.SetBounds(20, 56, alarmW - 40, 42);
            lblAlarmInfo.SetBounds(20, 108, alarmW - 40, 40);

            // ----- Riwayat: tombol Hapus ada di samping judul -----
            int ty = panelY + panelH + 14;
            lblHistoryHeading.Location = new Point(ox, ty);

            int tinggiTombol = 30;
            btnClearHistory.SetBounds(
                ox + lblHistoryHeading.PreferredSize.Width + 14,
                ty + (lblHistoryHeading.Height - tinggiTombol) / 2,
                130, tinggiTombol);

            if (lblAkses != null)
                lblAkses.Location = new Point(
                    ox + lblHistoryHeading.PreferredSize.Width + 14,
                    ty + (lblHistoryHeading.Height - lblAkses.Height) / 2);

            int minTabel = 140;
            int tableY = ty + 36;
            dgvHistory.SetBounds(ox, tableY, w, Math.Max(minTabel, h - tableY - padBottom));
            lblEmpty.SetBounds(0, dgvHistory.ColumnHeadersHeight + 16, dgvHistory.Width, 36);

            // Jika layar terlalu pendek, halaman bisa di-scroll
            AutoScrollMinSize = new Size(0, tableY + minTabel + padBottom);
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
            lblCapacityValue.Text = "0%";
            lblDistanceValue.Text = "40 cm";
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
            barTarget = Math.Max(0, Math.Min(100, kapasitas));
            tmrBar.Start();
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
            const int tinggiTempatSampah = 40;

            int jarakSampah;
            if (!int.TryParse(txtDistance.Text, out jarakSampah))
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Masukkan jarak dalam angka bulat.", NotifType.Peringatan);
                txtDistance.Focus();
                return;
            }

            if (jarakSampah < 0 || jarakSampah > tinggiTempatSampah)
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Jarak harus antara 0 sampai 40 cm.", NotifType.Peringatan);
                txtDistance.Focus();
                return;
            }

            double kapasitas = (tinggiTempatSampah - jarakSampah)
                                   / (double)tinggiTempatSampah * 100;

            string status;
            bool alarmAktif;

            if (kapasitas >= 90) { status = "PENUH"; alarmAktif = true; }
            else if (kapasitas >= 70) { status = "HAMPIR PENUH"; alarmAktif = true; }
            else { status = "NORMAL"; alarmAktif = false; }

            // ===================================================
            // SIMPAN DATA KE DATABASE SQL SERVER MENGGUNAKAN STORED PROCEDURE
            // ===================================================
            try
            {
                using (SqlConnection conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("sp_InsertMonitoring", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Mengirim parameter ke Stored Procedure sp_InsertMonitoring
                        cmd.Parameters.AddWithValue("@JarakSensor", jarakSampah + " cm");
                        cmd.Parameters.AddWithValue("@Kapasitas", kapasitas.ToString("F1") + "%");
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Alarm", alarmAktif ? "AKTIF" : "MATI");

                        cmd.ExecuteNonQuery(); // Eksekusi penyimpanan ke database
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan ke database: " + ex.Message, "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Tampilkan ke UI/Dashboard
            lblCapacityValue.Text = kapasitas.ToString("F1") + "%";
            lblDistanceValue.Text = jarakSampah + " cm";
            lblStatusValue.Text = status;
            UpdateStatusDisplay(status, alarmAktif, kapasitas);

            // Data terbaru di baris paling atas tabel riwayat aplikasi
            dgvHistory.Rows.Insert(0,
                DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                jarakSampah + " cm",
                kapasitas.ToString("F1") + "%",
                status,
                alarmAktif ? "AKTIF" : "MATI");

            DataGridViewRow row = dgvHistory.Rows[0];
            row.Cells["colStatus"].Style.ForeColor = WarnaStatus(status);
            row.Cells["colStatus"].Style.Font = fBold;
            row.Cells["colAlarm"].Style.ForeColor = alarmAktif ? redStatus : greenStatus;
            row.Cells["colAlarm"].Style.Font = fBold;

            dgvHistory.ClearSelection();
            dgvHistory.FirstDisplayedScrollingRowIndex = 0;
            lblEmpty.Visible = false;
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtDistance.Clear();
            lblCapacityValue.Text = "0%";
            lblDistanceValue.Text = "40 cm";
            lblStatusValue.Text = "NORMAL";
            UpdateStatusDisplay("NORMAL", false, 0);
            txtDistance.Focus();
        }

        private void btnClearHistory_Click(object sender, EventArgs e)
        {
            if (!Auth.Bisa(peran, Izin.HapusRiwayat))
            {
                Notif.Tampil(Pemilik, "Akses Ditolak",
                    "Hanya Admin yang dapat menghapus riwayat monitoring.", NotifType.Error);
                return;
            }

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

            if (ya)
            {
                dgvHistory.Rows.Clear();
                lblEmpty.Visible = true;
            }
        }

        // Handler berikut masih direferensikan oleh Form1.Designer.cs
        private void pnlCapacity_Paint(object sender, PaintEventArgs e) { }
        private void lblStatusTitle_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void lblCapacityValue_Click(object sender, EventArgs e) { }
        private void dgvHistory_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
    }

    // Bar kepenuhan: track membulat, warna sesuai status, penanda 70% dan 90%
    public class LevelBar : Panel
    {
        private double nilai;
        public Color Warna { get; set; } = Color.FromArgb(35, 139, 91);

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

            if (nilai > 0.5)
            {
                int fw = Math.Max(Height, (int)(track.Width * nilai / 100.0));
                using (GraphicsPath p = UI.RoundRect(new Rectangle(0, 0, fw, Height - 1), r))
                using (SolidBrush br = new SolidBrush(Warna))
                    g.FillPath(br, p);
            }

            using (Pen tick = new Pen(Color.FromArgb(170, 255, 255, 255), 2))
            {
                int x70 = (int)(track.Width * 0.70);
                int x90 = (int)(track.Width * 0.90);
                g.DrawLine(tick, x70, 4, x70, Height - 5);
                g.DrawLine(tick, x90, 4, x90, Height - 5);
            }
        }
    }
}