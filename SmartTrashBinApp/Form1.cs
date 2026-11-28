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
        private double barNow, barTarget;
        private Button btnRefreshHistory;

        public Form1() : this(UserRole.Operator) { }

        public Form1(UserRole peran)
        {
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

            dgvHistory.Columns["colTime"].FillWeight = 32;
            dgvHistory.Columns["colDistance"].FillWeight = 18;
            dgvHistory.Columns["colCapacity"].FillWeight = 18;
            dgvHistory.Columns["colStatus"].FillWeight = 18;
            dgvHistory.Columns["colAlarm"].FillWeight = 10;
            dgvHistory.Columns["colEdit"].FillWeight = 9;
            dgvHistory.Columns["colDelete"].FillWeight = 9;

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
            btnRefreshHistory.Click += (s, e) => MuatRiwayat();
            Controls.Add(btnRefreshHistory);

            Controls.Add(btnClearHistory);
            btnClearHistory.Enabled = true;
            btnClearHistory.Visible = true;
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
            btnSimulate.Enabled = true;
            btnSimulate.Visible = true;
            btnReset.Enabled = true;
            btnReset.Visible = true;
            btnClearHistory.Enabled = true;
            btnClearHistory.Visible = true;
            btnRefreshHistory.Enabled = true;
            btnRefreshHistory.Visible = true;
            dgvHistory.Columns["colEdit"].Visible = true;
            dgvHistory.Columns["colDelete"].Visible = true;
            pnlSimulation.Enabled = true;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ApplyDashboardLayout();
            MuatRiwayat();
        }

        private void MuatRiwayat()
        {
            List<Pembacaan> riwayat = DataStore.Riwayat;
            dgvHistory.Rows.Clear();

            foreach (Pembacaan pembacaan in riwayat)
            {
                int index = dgvHistory.Rows.Add(
                    pembacaan.Waktu.ToString("dd/MM/yyyy HH:mm:ss"),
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
            lblEmpty.Visible = riwayat.Count == 0;
            if (riwayat.Count > 0)
            {
                TampilkanPembacaan(riwayat[0]);
                dgvHistory.FirstDisplayedScrollingRowIndex = 0;
            }
        }

        private static string FormatJarak(double jarakCm)
        {
            return jarakCm.ToString("0.0", Indo) + " cm";
        }

        private static string FormatKapasitas(double kapasitas)
        {
            return kapasitas.ToString("F1", Indo) + "%";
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
            lblCapacityValue.Text = FormatKapasitas(pembacaan.Kapasitas);
            lblDistanceValue.Text = FormatJarak(pembacaan.JarakCm);
            lblStatusValue.Text = pembacaan.StatusText;
            UpdateStatusDisplay(pembacaan.StatusText, pembacaan.Alarm, pembacaan.Kapasitas);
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

            // ----- Aksi riwayat berada di samping judul -----
            int ty = panelY + panelH + 14;
            lblHistoryHeading.Location = new Point(ox, ty);

            int tinggiTombol = 30;
            int aksiX = ox + lblHistoryHeading.PreferredSize.Width + 14;
            btnRefreshHistory.SetBounds(aksiX, ty, 90, tinggiTombol);
            btnClearHistory.SetBounds(btnRefreshHistory.Right + 8, ty, 130, tinggiTombol);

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

        private void pnlCapacity_Paint(object sender, PaintEventArgs e)
        {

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
            const double tinggiTempatSampah = 40.0;

            // Terima "12,5" maupun "12.5"
            string teks = txtDistance.Text.Trim().Replace(',', '.');
            double jarakSampah;
            if (!double.TryParse(teks, NumberStyles.Float, CultureInfo.InvariantCulture, out jarakSampah))
            {
                Notif.Tampil(Pemilik, "Input Tidak Valid",
                    "Masukkan jarak dalam angka, contoh: 12 atau 12,5.", NotifType.Peringatan);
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

            jarakSampah = Math.Round(jarakSampah, 1);

            double kapasitas = (tinggiTempatSampah - jarakSampah)
                                   / tinggiTempatSampah * 100;

            string status;
            bool alarmAktif;

            if (kapasitas >= 90) { status = "PENUH"; alarmAktif = true; }
            else if (kapasitas >= 70) { status = "HAMPIR PENUH"; alarmAktif = true; }
            else { status = "NORMAL"; alarmAktif = false; }

            try
            {
                DataStore.TambahRiwayat(jarakSampah, kapasitas, status, alarmAktif);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan riwayat monitoring: " + ex.Message,
                    "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MuatRiwayat();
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

            try
            {
                DataStore.HapusSemuaRiwayat();
                MuatRiwayat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menghapus riwayat monitoring: " + ex.Message,
                    "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvHistory_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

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
            using (FormEditPembacaan dialog = new FormEditPembacaan(pembacaan))
            {
                if (dialog.ShowDialog(Pemilik) != DialogResult.OK) return;

                try
                {
                    DataStore.UbahRiwayat(dialog.Pembacaan);
                    MuatRiwayat();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal mengubah riwayat monitoring: " + ex.Message,
                        "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void HapusRiwayat(Pembacaan pembacaan)
        {
            bool ya = Notif.Konfirmasi(Pemilik, "Hapus Pembacaan",
                "Hapus pembacaan tanggal " + pembacaan.Waktu.ToString("dd/MM/yyyy HH:mm:ss") + "?",
                "Ya, Hapus", "Batal", NotifType.Peringatan);
            if (!ya) return;

            try
            {
                DataStore.HapusRiwayat(pembacaan.LogID);
                MuatRiwayat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menghapus pembacaan monitoring: " + ex.Message,
                    "Error Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public class FormEditPembacaan : Form
    {
        private readonly DateTimePicker waktu;
        private readonly NumericUpDown jarak;
        private readonly NumericUpDown kapasitas;
        private readonly ComboBox status;
        private readonly CheckBox alarm;
        private readonly int logId;

        public Pembacaan Pembacaan
        {
            get
            {
                return new Pembacaan
                {
                    LogID = logId,
                    Waktu = waktu.Value,
                    JarakCm = (double)jarak.Value,
                    Kapasitas = (double)kapasitas.Value,
                    StatusText = Convert.ToString(status.SelectedItem),
                    Alarm = alarm.Checked
                };
            }
        }

        public FormEditPembacaan(Pembacaan pembacaan)
        {
            logId = pembacaan.LogID;
            Text = "Ubah Pembacaan Monitoring";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(380, 365);
            Font = new Font("Segoe UI", 9F);

            Controls.Add(new Label { Text = "Waktu", AutoSize = true, Location = new Point(24, 18) });
            waktu = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy HH:mm:ss",
                Bounds = new Rectangle(24, 40, 332, 28),
                Value = pembacaan.Waktu
            };
            Controls.Add(waktu);

            Controls.Add(new Label { Text = "Jarak sensor (cm)", AutoSize = true, Location = new Point(24, 78) });
            jarak = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 200,
                DecimalPlaces = 1,
                Increment = 0.1M,
                Bounds = new Rectangle(24, 100, 150, 28),
                Value = (decimal)Math.Round(Math.Max(0, Math.Min(200, pembacaan.JarakCm)), 1)
            };
            Controls.Add(jarak);

            Controls.Add(new Label { Text = "Kapasitas (%)", AutoSize = true, Location = new Point(24, 138) });
            kapasitas = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                DecimalPlaces = 1,
                Increment = 0.1M,
                Bounds = new Rectangle(24, 160, 150, 28),
                Value = (decimal)Math.Round(Math.Max(0, Math.Min(100, pembacaan.Kapasitas)), 1)
            };
            Controls.Add(kapasitas);

            Controls.Add(new Label { Text = "Status", AutoSize = true, Location = new Point(24, 198) });
            status = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Bounds = new Rectangle(24, 220, 200, 28)
            };
            status.Items.AddRange(new object[] { "NORMAL", "HAMPIR PENUH", "PENUH" });
            if (!status.Items.Contains(pembacaan.StatusText)) status.Items.Add(pembacaan.StatusText);
            status.SelectedItem = pembacaan.StatusText;
            Controls.Add(status);

            alarm = new CheckBox
            {
                Text = "Alarm aktif",
                AutoSize = true,
                Location = new Point(24, 260),
                Checked = pembacaan.Alarm
            };
            Controls.Add(alarm);

            Button simpan = new Button
            {
                Text = "Simpan",
                DialogResult = DialogResult.OK,
                Bounds = new Rectangle(196, 310, 160, 36)
            };
            Button batal = new Button
            {
                Text = "Batal",
                DialogResult = DialogResult.Cancel,
                Bounds = new Rectangle(24, 310, 150, 36)
            };
            Controls.Add(simpan);
            Controls.Add(batal);
            AcceptButton = simpan;
            CancelButton = batal;
        }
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