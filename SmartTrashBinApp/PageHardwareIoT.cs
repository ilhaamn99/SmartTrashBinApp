using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO.Ports;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public sealed class PageHardwareIoT : UserControl
    {
        [DataContract]
        private sealed class StatusPerangkat
        {
            [DataMember(Name = "persen", IsRequired = true)] public int Persen { get; set; }
            [DataMember(Name = "jarak", IsRequired = true)] public double Jarak { get; set; }
            [DataMember(Name = "kunci", IsRequired = true)] public string Kunci { get; set; }
            [DataMember(Name = "mode", IsRequired = true)] public string Mode { get; set; }
            [DataMember(Name = "ip", IsRequired = true)] public string Ip { get; set; }
        }

        private readonly Color hijau = Color.FromArgb(20, 91, 59);
        private readonly Color hijauMuda = Color.FromArgb(235, 245, 237);
        private readonly Color teksRedup = Color.FromArgb(112, 126, 118);
        private readonly Color biru = Color.FromArgb(48, 99, 175);
        private readonly Color oranye = Color.FromArgb(225, 139, 32);
        private readonly Color merah = Color.FromArgb(199, 59, 59);
        private readonly ComboBox cmbMode = new ComboBox();
        private readonly ComboBox cmbPort = new ComboBox();
        private readonly ComboBox cmbBin = new ComboBox();
        private readonly TextBox txtIp = new TextBox();
        private readonly Button btnRefreshPort = new Button();
        private readonly Button btnKoneksi = new Button();
        private readonly Label lblKoneksi = new Label();
        private readonly Label lblPersen = new Label();
        private Label lblJarak = new Label();
        private Label lblStatusTong = new Label();
        private Label lblStatusServo = new Label();
        private Label lblDetailServo = new Label();
        private Label lblStatusBuzzer = new Label();
        private Label lblDetailBuzzer = new Label();
        private readonly Label lblIpPerangkat = new Label();
        private readonly Label lblPesan = new Label();
        private readonly ListBox lstLog = new ListBox();
        private readonly List<Button> tombolPerintah = new List<Button>();
        private readonly ProgressBar barKapasitas = new ProgressBar();
        private readonly System.Windows.Forms.Timer timerPulseKoneksi = new System.Windows.Forms.Timer { Interval = 35 };
        private readonly System.Windows.Forms.Timer timerScrollLog = new System.Windows.Forms.Timer { Interval = 24 };
        private bool koneksiLive;
        private float fasePulseKoneksi;
        private System.Threading.Timer timerHttp;
        private SerialPort serial;
        private int pollingBerjalan;
        private int penyimpananBerjalan;
        private bool sedangCooldownPerintah;
        private DateTime buzzerTesSampai = DateTime.MinValue;
        private System.Windows.Forms.Timer timerBuzzerTes;
        private volatile bool ditutup;
        private string ipTerhubung = "192.168.43.100";
        private readonly object kunciSimpan = new object();
        private static volatile bool schemaDiperiksa;
        private DateTime pembacaanTerakhirDisimpan = DateTime.MinValue;
        private double persenTerakhirDisimpan = -100;
        private int binTerakhirDisimpan = -1;

        private TableLayoutPanel root;

        public PageHardwareIoT()
        {
            AutoScroll = false;
            BackColor = hijauMuda;
            BuildUi();
            timerPulseKoneksi.Tick += (s, e) =>
            {
                if (!koneksiLive || UI.ReducedMotion) return;
                fasePulseKoneksi += 0.045f;
                if (fasePulseKoneksi >= 1f) fasePulseKoneksi = 0f;
                lblKoneksi.Invalidate();
            };
            timerScrollLog.Tick += TimerScrollLog_Tick;
            MuatTempatSampah();
            RefreshPort();
            cmbMode.SelectedIndex = 0;
            cmbMode.SelectedIndexChanged += (s, e) => AturPilihanKoneksi();
            cmbBin.SelectedIndexChanged += (s, e) => ResetPenyimpanan();
            btnRefreshPort.Click += (s, e) =>
            {
                if (timerHttp == null && serial == null) cmbMode.SelectedIndex = 1;
                RefreshPort(true);
            };
            btnKoneksi.Click += (s, e) =>
            {
                if (timerHttp != null || serial != null)
                {
                    Disconnect();
                    PostStatus("Koneksi diputus.");
                }
                else
                {
                    Connect();
                }
            };
            timerBuzzerTes = new System.Windows.Forms.Timer { Interval = 1200 };
            timerBuzzerTes.Tick += (s, e) =>
            {
                timerBuzzerTes.Stop();
                if (!ditutup && DateTime.UtcNow >= buzzerTesSampai)
                    PerbaruiBadgeBuzzer(false, "Standby");
            };
            AturPilihanKoneksi();
            SetBadgeKoneksi("Terputus", merah);
            ResetIndikatorPerangkat();
            CatatLog("Siap. Pilih tempat sampah dan hubungkan perangkat.");
        }

        private void BuildUi()
        {
            root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 812,
                BackColor = hijauMuda,
                Padding = new Padding(22, 18, 22, 18),
                ColumnCount = 1,
                RowCount = 4,
                AutoScroll = false
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 282));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 286));
            Controls.Add(root);
            Resize += (s, e) => SesuaikanUkuranKonten();
            SesuaikanUkuranKonten();

            Panel koneksi = Kartu();
            TableLayoutPanel cfg = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 4, RowCount = 3, BackColor = Color.White };
            cfg.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            cfg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cfg.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            cfg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cfg.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            cfg.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            cfg.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            cfg.Controls.Add(BuatJudul("Mode koneksi"), 0, 0);
            cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMode.Dock = DockStyle.Fill;
            cmbMode.Items.AddRange(new object[] { "Wi-Fi (IP Address)", "Kabel USB (COM Port)" });
            cfg.Controls.Add(cmbMode, 1, 0);
            cfg.Controls.Add(BuatJudul("Tempat sampah"), 2, 0);
            cmbBin.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBin.Dock = DockStyle.Fill;
            cfg.Controls.Add(cmbBin, 3, 0);
            cfg.Controls.Add(BuatJudul("Alamat ESP32"), 0, 1);
            txtIp.Text = "192.168.43.100";
            txtIp.Dock = DockStyle.Fill;
            cfg.Controls.Add(txtIp, 1, 1);
            cfg.Controls.Add(BuatJudul("Port COM"), 2, 1);
            cmbPort.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPort.Dock = DockStyle.Fill;
            cfg.Controls.Add(cmbPort, 3, 1);
            cfg.Controls.Add(new Label { Text = "Pilih Wi-Fi atau USB Serial. USB CP2102 memakai baud rate 115200.", Dock = DockStyle.Fill, ForeColor = teksRedup, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
            cfg.SetColumnSpan(cfg.GetControlFromPosition(0, 2), 2);
            FlowLayoutPanel aksiKoneksi = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            btnKoneksi.Text = "Connect";
            btnRefreshPort.Text = "Refresh Port";
            GayaTombol(btnKoneksi, true);
            GayaTombol(btnRefreshPort, false);
            aksiKoneksi.Controls.Add(btnKoneksi);
            aksiKoneksi.Controls.Add(btnRefreshPort);
            cfg.Controls.Add(aksiKoneksi, 2, 2);
            cfg.SetColumnSpan(aksiKoneksi, 2);
            koneksi.Controls.Add(cfg);
            root.Controls.Add(koneksi, 0, 0);

            TableLayoutPanel live = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = hijauMuda, Padding = new Padding(0, 12, 0, 0) };
            live.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            live.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            live.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
            live.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            Panel kapasitas = Kartu();
            kapasitas.Padding = new Padding(18);
            TableLayoutPanel kapasitasGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White, Margin = new Padding(0) };
            kapasitasGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            kapasitasGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            kapasitasGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            kapasitasGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            Label title = BuatJudul("Kapasitas tong");
            title.AutoSize = false;
            title.Dock = DockStyle.Fill;
            title.Margin = new Padding(0);
            title.TextAlign = ContentAlignment.MiddleLeft;
            lblPersen.Text = "--%";
            lblPersen.Font = new Font("Segoe UI", 32F, FontStyle.Bold);
            lblPersen.ForeColor = hijau;
            lblPersen.AutoSize = false;
            lblPersen.Dock = DockStyle.Fill;
            lblPersen.Margin = new Padding(0);
            lblPersen.TextAlign = ContentAlignment.MiddleLeft;
            barKapasitas.Dock = DockStyle.Fill;
            barKapasitas.Margin = new Padding(0);
            barKapasitas.Height = 22;
            barKapasitas.Maximum = 100;
            kapasitasGrid.Controls.Add(title, 0, 0);
            kapasitasGrid.Controls.Add(lblPersen, 0, 1);
            kapasitasGrid.Controls.Add(barKapasitas, 0, 2);
            kapasitas.Controls.Add(kapasitasGrid);
            live.Controls.Add(kapasitas, 0, 0);

            Panel sensor = Kartu();
            sensor.Controls.Add(new Label { Text = "Jarak sensor", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = teksRedup, BackColor = Color.White, Location = new Point(18, 15), AutoSize = true });
            lblJarak = Nilai("-- cm");
            lblJarak.Dock = DockStyle.None;
            lblJarak.AutoSize = false;
            lblJarak.Location = new Point(18, 45);
            lblJarak.Size = new Size(260, 70);
            sensor.Controls.Add(lblJarak);
            live.Controls.Add(sensor, 1, 0);

            Panel status = Kartu();
            status.Padding = new Padding(18, 8, 18, 8);
            lblStatusTong = Nilai("Belum terhubung");
            lblStatusTong.Dock = DockStyle.None;
            lblStatusTong.AutoSize = false;
            lblStatusTong.Location = new Point(18, 45);
            lblStatusTong.Size = new Size(240, 45);
            lblStatusTong.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            status.Controls.Add(lblStatusTong);
            Label judulStatus = BuatJudul("Status tong");
            judulStatus.Location = new Point(18, 14);
            status.Controls.Add(judulStatus);
            live.Controls.Add(status, 0, 1);
            Panel kunci = Kartu();
            kunci.Padding = new Padding(16, 10, 16, 10);
            TableLayoutPanel kunciGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Color.White };
            kunciGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            kunciGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            kunciGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            kunciGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            kunciGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            kunciGrid.Controls.Add(BuatJudul("Status Tutup Tong (Servo)"), 0, 0);
            kunciGrid.Controls.Add(BuatJudul("Status Alarm (Buzzer)"), 1, 0);

            lblStatusServo = BuatBadge("--", teksRedup);
            lblStatusBuzzer = BuatBadge("DIAM", teksRedup);
            lblDetailServo = BuatSubStatus("Menunggu koneksi");
            lblDetailBuzzer = BuatSubStatus("Standby");

            kunciGrid.Controls.Add(lblStatusServo, 0, 1);
            kunciGrid.Controls.Add(lblStatusBuzzer, 1, 1);
            kunciGrid.Controls.Add(lblDetailServo, 0, 2);
            kunciGrid.Controls.Add(lblDetailBuzzer, 1, 2);
            kunci.Controls.Add(kunciGrid);
            live.Controls.Add(kunci, 1, 1);
            root.Controls.Add(live, 0, 1);

            FlowLayoutPanel buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 10, 0, 0), BackColor = hijauMuda };
            TambahPerintah(buttons, "Kunci Tutup (Lock)", "LOCK");
            TambahPerintah(buttons, "Buka Kunci (Unlock)", "UNLOCK");
            TambahPerintah(buttons, "Mode Otomatis", "AUTO");
            TambahPerintah(buttons, "Tes Buzzer", "BEEP");
            root.Controls.Add(buttons, 0, 2);

            Panel statusPanel = Kartu();
            statusPanel.Padding = new Padding(16, 10, 16, 10);

            Panel statusBar = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.White };
            lblKoneksi.Text = "Terputus";
            lblKoneksi.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblKoneksi.AutoSize = false;
            lblKoneksi.Width = 128;
            lblKoneksi.Dock = DockStyle.Left;
            lblKoneksi.TextAlign = ContentAlignment.MiddleCenter;
            lblKoneksi.Paint += LblKoneksi_Paint;
            UI.Bulatkan(lblKoneksi, 8);

            lblIpPerangkat.Text = "IP: -";
            lblIpPerangkat.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblIpPerangkat.ForeColor = teksRedup;
            lblIpPerangkat.AutoSize = true;
            lblIpPerangkat.Dock = DockStyle.Right;
            lblIpPerangkat.TextAlign = ContentAlignment.MiddleRight;

            lblPesan.Text = "Pilih tempat sampah dan hubungkan perangkat.";
            lblPesan.Font = new Font("Segoe UI", 9.5F);
            lblPesan.ForeColor = Color.FromArgb(43, 57, 50);
            lblPesan.Dock = DockStyle.Fill;
            lblPesan.Padding = new Padding(12, 0, 12, 0);
            lblPesan.AutoEllipsis = true;
            lblPesan.TextAlign = ContentAlignment.MiddleLeft;

            statusBar.Controls.Add(lblPesan);
            statusBar.Controls.Add(lblIpPerangkat);
            statusBar.Controls.Add(lblKoneksi);

            lstLog.Dock = DockStyle.Top;
            lstLog.Height = 200;
            lstLog.BorderStyle = BorderStyle.None;
            lstLog.BackColor = Color.FromArgb(247, 250, 248);
            lstLog.ForeColor = Color.FromArgb(55, 72, 63);
            lstLog.Font = new Font("Consolas", 8.5F);
            lstLog.IntegralHeight = false;

            Panel logContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 212,
                Padding = new Padding(8, 6, 8, 6),
                BackColor = Color.FromArgb(247, 250, 248)
            };
            logContainer.Controls.Add(lstLog);

            Panel logWrap = new Panel { Dock = DockStyle.Top, Height = 220, Padding = new Padding(0, 8, 0, 0), BackColor = Color.White };
            logWrap.Controls.Add(logContainer);

            statusPanel.Controls.Add(logWrap);
            statusPanel.Controls.Add(statusBar);
            root.Controls.Add(statusPanel, 0, 3);
        }

        public void SesuaikanUkuranKonten()
        {
            if (root == null || IsDisposed) return;
            int parentH = Parent != null ? Parent.ClientSize.Height : 0;
            int targetH = Math.Max(parentH, root.Bottom + 30);
            if (Height != targetH) Height = targetH;
        }

        private Panel Kartu()
        {
            return new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, 10, 10), BorderStyle = BorderStyle.FixedSingle };
        }

        private Label BuatJudul(string teks)
        {
            return new Label { Text = teks, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = teksRedup, BackColor = Color.White, AutoSize = true, Anchor = AnchorStyles.Left };
        }

        private Label Nilai(string teks)
        {
            return new Label { Text = teks, Font = new Font("Segoe UI", 17F, FontStyle.Bold), ForeColor = hijau, BackColor = Color.White, AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        }

        private Label BuatBadge(string teks, Color warna)
        {
            Label l = new Label
            {
                Text = teks,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = warna,
                BackColor = UI.Tint(warna, 88),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 10, 2),
                TextAlign = ContentAlignment.MiddleCenter
            };
            UI.Bulatkan(l, 8);
            return l;
        }

        private Label BuatSubStatus(string teks)
        {
            return new Label
            {
                Text = teks,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = teksRedup,
                BackColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private void GayaTombol(Button tombol, bool utama)
        {
            tombol.AutoSize = true;
            tombol.Height = 32;
            tombol.FlatStyle = FlatStyle.Flat;
            tombol.FlatAppearance.BorderSize = 0;
            tombol.BackColor = utama ? hijau : Color.FromArgb(235, 245, 237);
            tombol.ForeColor = utama ? Color.White : hijau;
            tombol.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            tombol.Cursor = Cursors.Hand;
            tombol.UseVisualStyleBackColor = false;
        }

        private void TambahPerintah(FlowLayoutPanel panel, string caption, string command)
        {
            Button b = new Button { Text = caption, Tag = command, Margin = new Padding(0, 0, 10, 0) };
            GayaTombol(b, true);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(35, 112, 77);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(13, 69, 45);
            b.MouseEnter += (s, e) => { if (b.Enabled) b.BackColor = Color.FromArgb(35, 112, 77); };
            b.MouseLeave += (s, e) => { if (b.Enabled) b.BackColor = hijau; };
            b.MouseDown += (s, e) => { if (b.Enabled && e.Button == MouseButtons.Left) b.BackColor = Color.FromArgb(13, 69, 45); };
            b.MouseUp += (s, e) =>
            {
                if (b.Enabled) b.BackColor = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position))
                    ? Color.FromArgb(35, 112, 77) : hijau;
            };
            tombolPerintah.Add(b);
            b.Click += async (s, e) => await JalankanPerintahDenganCooldownAsync(command);
            panel.Controls.Add(b);
        }

        private void MuatTempatSampah()
        {
            List<TempatSampah> daftar = DataStore.Tong;
            foreach (TempatSampah bin in daftar)
                if (bin.Aktif) cmbBin.Items.Add(new BinPilihan(bin));
            if (cmbBin.Items.Count > 0) cmbBin.SelectedIndex = 0;
        }

        private sealed class BinPilihan
        {
            public TempatSampah Bin { get; private set; }
            public BinPilihan(TempatSampah bin) { Bin = bin; }
            public override string ToString() { return Bin.Kode + " - " + Bin.NamaLokasi; }
        }

        private TempatSampah BinTerpilih()
        {
            BinPilihan pilihan = cmbBin.SelectedItem as BinPilihan;
            return pilihan == null ? null : pilihan.Bin;
        }

        private void RefreshPort(bool tampilkanHasil = false)
        {
            cmbPort.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports, StringComparer.OrdinalIgnoreCase);
            cmbPort.Items.AddRange(ports);
            if (ports.Length > 0)
            {
                cmbPort.SelectedIndex = 0;
                if (tampilkanHasil) lblPesan.Text = "Ditemukan " + ports.Length.ToString(CultureInfo.InvariantCulture) + " port serial: " + ports[0];
            }
            else
            {
                cmbPort.SelectedIndex = -1;
                if (tampilkanHasil) lblPesan.Text = "Tidak ada perangkat USB/COM terdeteksi. Pastikan kabel data ESP32 tercolok.";
            }
            AturPilihanKoneksi();
        }

        private void AturPilihanKoneksi()
        {
            bool wifi = cmbMode.SelectedIndex == 0;
            bool tidakTerhubung = timerHttp == null && serial == null;
            txtIp.Enabled = wifi && tidakTerhubung;
            cmbPort.Enabled = !wifi && tidakTerhubung;
            btnRefreshPort.Enabled = tidakTerhubung;
        }

        private void Connect()
        {
            if (BinTerpilih() == null)
            {
                lblPesan.Text = "Pilih tempat sampah aktif sebelum menghubungkan perangkat.";
                return;
            }
            try
            {
                if (cmbMode.SelectedIndex == 0)
                {
                    IPAddress alamat;
                    string ipInput = txtIp.Text.Trim();
                    if (!IPAddress.TryParse(ipInput, out alamat))
                    {
                        lblPesan.Text = "Alamat IP tidak valid.";
                        return;
                    }
                    ipTerhubung = alamat.ToString();
                    timerHttp = new System.Threading.Timer(PollHttp, null, 0, 1000);
                }
                else
                {
                    if (cmbPort.SelectedItem == null)
                    {
                        lblPesan.Text = "Pilih port COM atau tekan Refresh Port.";
                        return;
                    }
                    serial = new SerialPort(cmbPort.SelectedItem.ToString(), 115200, Parity.None, 8, StopBits.One);
                    serial.NewLine = "\n";
                    serial.ReadTimeout = 500;
                    serial.Open();
                    serial.DataReceived += Serial_DataReceived;
                }
                btnKoneksi.Text = "Disconnect";
                SetBadgeKoneksi("Menghubungkan...", oranye);
                PostStatus("Menunggu data ESP32...");
                AturPilihanKoneksi();
            }
            catch (Exception ex)
            {
                Disconnect();
                PostStatus("Gagal menghubungkan: " + ex.Message);
            }
        }

        private void Disconnect()
        {
            if (timerHttp != null)
            {
                timerHttp.Dispose();
                timerHttp = null;
            }
            if (serial != null)
            {
                serial.DataReceived -= Serial_DataReceived;
                try { if (serial.IsOpen) serial.Close(); }
                finally { serial.Dispose(); serial = null; }
            }
            buzzerTesSampai = DateTime.MinValue;
            timerBuzzerTes?.Stop();
            btnKoneksi.Text = "Connect";
            SetBadgeKoneksi("Terputus", merah);
            ResetIndikatorPerangkat();
            AturPilihanKoneksi();
        }

        private void SetBadgeKoneksi(string teks, Color warna)
        {
            koneksiLive = string.Equals(teks, "Terhubung", StringComparison.OrdinalIgnoreCase);
            lblKoneksi.Text = teks;
            lblKoneksi.ForeColor = warna;
            lblKoneksi.BackColor = UI.Tint(warna, 88);
            if (koneksiLive && !UI.ReducedMotion)
            {
                if (!timerPulseKoneksi.Enabled) timerPulseKoneksi.Start();
            }
            else
            {
                timerPulseKoneksi.Stop();
                fasePulseKoneksi = 0f;
            }
            lblKoneksi.Invalidate();
        }

        private void LblKoneksi_Paint(object sender, PaintEventArgs e)
        {
            if (!koneksiLive) return;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float cx = 11f, cy = lblKoneksi.Height / 2f;
            if (!UI.ReducedMotion)
            {
                float radius = 3f + fasePulseKoneksi * 7f;
                int alpha = (int)(110 * (1f - fasePulseKoneksi));
                using (Pen ring = new Pen(Color.FromArgb(alpha, hijau), 1.4f))
                    e.Graphics.DrawEllipse(ring, cx - radius, cy - radius, radius * 2, radius * 2);
            }
            using (SolidBrush titik = new SolidBrush(hijau))
                e.Graphics.FillEllipse(titik, cx - 3, cy - 3, 6, 6);
        }

        private void PerbaruiBadgeServo(string statusTeks, Color warna, string detail)
        {
            lblStatusServo.Text = statusTeks;
            lblStatusServo.ForeColor = warna;
            lblStatusServo.BackColor = UI.Tint(warna, 88);
            lblDetailServo.Text = detail;
        }

        private void PerbaruiBadgeBuzzer(bool bunyi, string detail)
        {
            Color warna = bunyi ? merah : teksRedup;
            lblStatusBuzzer.Text = bunyi ? "BUNYI" : "DIAM";
            lblStatusBuzzer.ForeColor = warna;
            lblStatusBuzzer.BackColor = UI.Tint(warna, 88);
            lblDetailBuzzer.Text = detail;
        }

        private void ResetIndikatorPerangkat()
        {
            lblStatusTong.Text = "Belum terhubung";
            lblStatusTong.ForeColor = teksRedup;
            PerbaruiBadgeServo("--", teksRedup, "Menunggu koneksi");
            PerbaruiBadgeBuzzer(false, "Standby");
        }

        private void CatatLog(string pesan)
        {
            if (ditutup || IsDisposed) return;
            string entri = "[" + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + pesan;
            if (lstLog.Items.Count > 0)
            {
                int terakhir = lstLog.Items.Count - 1;
                string sebelumnya = Convert.ToString(lstLog.Items[terakhir]) ?? "";
                if (sebelumnya.Length > 11 && string.Equals(sebelumnya.Substring(11), pesan, StringComparison.Ordinal))
                {
                    lstLog.Items[terakhir] = entri;
                    MulaiScrollLog();
                    return;
                }
            }
            lstLog.Items.Add(entri);
            while (lstLog.Items.Count > 50)
                lstLog.Items.RemoveAt(0);
            MulaiScrollLog();
        }

        private void MulaiScrollLog()
        {
            if (lstLog.Items.Count == 0) return;
            if (UI.ReducedMotion)
            {
                lstLog.TopIndex = Math.Max(0, lstLog.Items.Count - Math.Max(1, lstLog.ClientSize.Height / Math.Max(1, lstLog.ItemHeight)));
                return;
            }
            if (!timerScrollLog.Enabled) timerScrollLog.Start();
        }

        private void TimerScrollLog_Tick(object sender, EventArgs e)
        {
            if (ditutup || IsDisposed || lstLog.Items.Count == 0)
            {
                timerScrollLog.Stop();
                return;
            }
            int barisTerlihat = Math.Max(1, lstLog.ClientSize.Height / Math.Max(1, lstLog.ItemHeight));
            int tujuan = Math.Max(0, lstLog.Items.Count - barisTerlihat);
            int sekarang = lstLog.TopIndex;
            if (sekarang >= tujuan)
            {
                timerScrollLog.Stop();
                return;
            }
            int langkah = Math.Max(1, (tujuan - sekarang + 3) / 4);
            lstLog.TopIndex = Math.Min(tujuan, sekarang + langkah);
        }

        private void PutusKoneksiOtomatis(string alasan)
        {
            if (ditutup || IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(PutusKoneksiOtomatis), alasan); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            if (ditutup) return;
            bool masihAktif = timerHttp != null || serial != null;
            if (masihAktif)
                Disconnect();
            else
                SetBadgeKoneksi("Terputus", merah);
            lblPesan.Text = alasan;
            CatatLog(alasan);
        }

        private async void PollHttp(object state)
        {
            if (ditutup || Interlocked.Exchange(ref pollingBerjalan, 1) != 0) return;
            try
            {
                if (ditutup) return;
                string address = ipTerhubung;
                if (string.IsNullOrWhiteSpace(address)) return;
                string json = await GetHttpAsync("http://" + address + "/status");
                if (ditutup) return;
                StatusPerangkat status = Deserialize(json);
                PostReading(status);
            }
            catch (Exception ex)
            {
                if (!ditutup) PutusKoneksiOtomatis("Koneksi Wi-Fi terputus: " + ex.Message);
            }
            finally { Interlocked.Exchange(ref pollingBerjalan, 0); }
        }

        private static async Task<string> GetHttpAsync(string address)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(address);
            request.Method = "GET";
            request.Timeout = 10000;
            request.ReadWriteTimeout = 10000;
            Task<WebResponse> responseTask = request.GetResponseAsync();
            if (await Task.WhenAny(responseTask, Task.Delay(10000)) != responseTask)
            {
                request.Abort();
                var _ = responseTask.ContinueWith(t => { var __ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                throw new TimeoutException("ESP32 tidak merespons dalam 10 detik.");
            }
            using (WebResponse response = await responseTask)
            using (System.IO.Stream stream = response.GetResponseStream())
            {
                if (stream == null) throw new System.IO.IOException("Respon perangkat kosong.");
                using (System.IO.StreamReader reader = new System.IO.StreamReader(stream, Encoding.UTF8))
                    return await reader.ReadToEndAsync();
            }
        }

        private static StatusPerangkat Deserialize(string json)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(StatusPerangkat));
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                StatusPerangkat status = serializer.ReadObject(stream) as StatusPerangkat;
                if (status == null || status.Persen < 0 || status.Persen > 100 || double.IsNaN(status.Jarak) || double.IsInfinity(status.Jarak))
                    throw new FormatException("Data status ESP32 tidak valid.");
                return status;
            }
        }

        private void Serial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort port = sender as SerialPort;
            if (port == null) return;
            try
            {
                string line = port.ReadLine().Trim();
                if (line.StartsWith("DATA|", StringComparison.Ordinal))
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke(new Action(() => ParseSerialLine(line)));
                }
                else if (line.StartsWith("WIFI_IP=", StringComparison.Ordinal))
                {
                    PostStatus("Wi-Fi ESP32: " + line.Substring(8));
                    PostIp(line.Substring(8));
                }
            }
            catch (TimeoutException) { }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            catch (UnauthorizedAccessException ex) { PutusKoneksiOtomatis("Koneksi USB Serial terputus: " + ex.Message); }
            catch (System.IO.IOException ex) { PutusKoneksiOtomatis("Koneksi Serial terputus: " + ex.Message); }
            catch (Exception ex) { PostStatus("Error serial: " + ex.Message); }
        }

        private void ParseSerialLine(string line)
        {
            if (ditutup || IsDisposed) return;
            try
            {
                Dictionary<string, string> fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                string[] parts = line.Split('|');
                for (int i = 1; i < parts.Length; i++)
                {
                    int equals = parts[i].IndexOf('=');
                    if (equals > 0) fields[parts[i].Substring(0, equals)] = parts[i].Substring(equals + 1);
                }
                int p;
                double d;
                if (!fields.ContainsKey("PERSEN") || !int.TryParse(fields["PERSEN"], NumberStyles.Integer, CultureInfo.InvariantCulture, out p) || p < 0 || p > 100 ||
                    !fields.ContainsKey("JARAK") || !double.TryParse(fields["JARAK"], NumberStyles.Float, CultureInfo.InvariantCulture, out d) || double.IsNaN(d) || double.IsInfinity(d))
                    throw new FormatException("Format data serial tidak dikenal.");
                PostReading(new StatusPerangkat { Persen = p, Jarak = d, Kunci = fields.ContainsKey("KUNCI") ? fields["KUNCI"] : "-", Mode = fields.ContainsKey("MODE") ? fields["MODE"] : "-", Ip = "-" });
            }
            catch (Exception ex) { lblPesan.Text = "Data serial tidak valid: " + ex.Message; }
        }

        private void PostReading(StatusPerangkat status)
        {
            if (status == null || ditutup || IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<StatusPerangkat>(PostReading), status); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            if (ditutup || (timerHttp == null && (serial == null || !serial.IsOpen))) return;
            bool baruTerhubung = lblKoneksi.Text != "Terhubung";
            SetBadgeKoneksi("Terhubung", hijau);
            lblPesan.Text = "Data perangkat diterima.";
            if (baruTerhubung) CatatLog("Terhubung dan menerima data dari ESP32.");
            lblIpPerangkat.Text = "IP: " + (string.IsNullOrWhiteSpace(status.Ip) ? "-" : status.Ip);
            if (status.Jarak >= 0)
                lblJarak.Text = status.Jarak.ToString("0.0", CultureInfo.InvariantCulture) + " cm";
            else lblJarak.Text = "Tidak terbaca";
            int persen = Math.Max(0, Math.Min(100, status.Persen));
            barKapasitas.Value = persen;
            lblPersen.Text = persen.ToString(CultureInfo.InvariantCulture) + "%";
            lblStatusTong.Text = persen >= 100 ? "PENUH" : persen >= 85 ? "HAMPIR PENUH" : "NORMAL";
            lblStatusTong.ForeColor = persen >= 100 ? merah : persen >= 85 ? oranye : hijau;

            bool terkunci = string.Equals(status.Kunci, "LOCKED", StringComparison.OrdinalIgnoreCase);
            bool modeAuto = string.Equals(status.Mode, "AUTO", StringComparison.OrdinalIgnoreCase);
            if (modeAuto)
                PerbaruiBadgeServo("MODE AUTO", biru, terkunci ? "Otomatis • Tutup terkunci" : "Otomatis • Tutup terbuka");
            else if (terkunci)
                PerbaruiBadgeServo("TERTUTUP", oranye, "Manual • Servo mengunci");
            else
                PerbaruiBadgeServo("TERBUKA", hijau, "Manual • Servo terbuka");

            bool tesAktif = DateTime.UtcNow < buzzerTesSampai;
            bool alarmPenuh = persen >= 85;
            if (alarmPenuh)
                PerbaruiBadgeBuzzer(true, "Kapasitas >= 85%");
            else if (tesAktif)
                PerbaruiBadgeBuzzer(true, "Tes Buzzer aktif");
            else
                PerbaruiBadgeBuzzer(false, "Standby");

            if (status.Jarak >= 0) PertimbangkanSimpan(status, persen);
        }

        private void PertimbangkanSimpan(StatusPerangkat status, int persen)
        {
            if (ditutup) return;
            TempatSampah bin = BinTerpilih();
            if (bin == null) return;
            DateTime now = DateTime.UtcNow;
            bool perluSimpan;
            lock (kunciSimpan)
            {
                perluSimpan = binTerakhirDisimpan != bin.BinID || pembacaanTerakhirDisimpan == DateTime.MinValue ||
                    now - pembacaanTerakhirDisimpan >= TimeSpan.FromSeconds(5) || Math.Abs(persen - persenTerakhirDisimpan) >= 2.0;
            }
            if (!perluSimpan || Interlocked.CompareExchange(ref penyimpananBerjalan, 1, 0) != 0) return;
            Task.Run(() => SimpanPembacaan(status, persen, bin));
        }

        private void SimpanPembacaan(StatusPerangkat status, int persen, TempatSampah bin)
        {
            try
            {
                if (ditutup) return;
                string statusTong = persen >= 100 ? "PENUH" : persen >= 85 ? "HAMPIR PENUH" : "NORMAL";
                using (SqlConnection conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();
                    if (!schemaDiperiksa)
                    {
                        using (SqlCommand schema = new SqlCommand(
                            "IF COL_LENGTH('dbo.TrashBins', 'KapasitasTerakhir') IS NULL ALTER TABLE dbo.TrashBins ADD KapasitasTerakhir DECIMAL(5,2) NULL; " +
                            "IF COL_LENGTH('dbo.TrashBins', 'JarakTerakhir') IS NULL ALTER TABLE dbo.TrashBins ADD JarakTerakhir DECIMAL(6,2) NULL; " +
                            "IF COL_LENGTH('dbo.TrashBins', 'StatusKapasitas') IS NULL ALTER TABLE dbo.TrashBins ADD StatusKapasitas VARCHAR(20) NULL; " +
                            "IF COL_LENGTH('dbo.TrashBins', 'ModeKunci') IS NULL ALTER TABLE dbo.TrashBins ADD ModeKunci VARCHAR(10) NULL;", conn))
                            schema.ExecuteNonQuery();
                        schemaDiperiksa = true;
                    }
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.TrashBins SET KapasitasTerakhir=@persen, JarakTerakhir=@jarak, StatusKapasitas=@status, ModeKunci=@mode WHERE BinID=@binId;", conn))
                    {
                        cmd.Parameters.Add("@persen", SqlDbType.Decimal).Value = persen;
                        cmd.Parameters["@persen"].Precision = 5;
                        cmd.Parameters["@persen"].Scale = 2;
                        cmd.Parameters.Add("@jarak", SqlDbType.Decimal).Value = status.Jarak;
                        cmd.Parameters["@jarak"].Precision = 6;
                        cmd.Parameters["@jarak"].Scale = 2;
                        cmd.Parameters.Add("@status", SqlDbType.VarChar, 20).Value = statusTong;
                        cmd.Parameters.Add("@mode", SqlDbType.VarChar, 10).Value = string.Equals(status.Mode, "AUTO", StringComparison.OrdinalIgnoreCase) ? "AUTO" : "MANUAL";
                        cmd.Parameters.Add("@binId", SqlDbType.Int).Value = bin.BinID;
                        cmd.ExecuteNonQuery();
                    }
                }
                DataStore.TambahRiwayat(DataStore.CompanyCode, bin.BinID, DateTime.Now, status.Jarak, persen, statusTong, persen >= 85, "Hardware IoT");
                lock (kunciSimpan)
                {
                    pembacaanTerakhirDisimpan = DateTime.UtcNow;
                    persenTerakhirDisimpan = persen;
                    binTerakhirDisimpan = bin.BinID;
                }
                PostStatus("Pembacaan dan status tempat sampah tersimpan.");
            }
            catch (Exception ex) { PostStatus("Gagal menyimpan pembacaan: " + ex.Message); }
            finally { Interlocked.Exchange(ref penyimpananBerjalan, 0); }
        }

        private void ResetPenyimpanan()
        {
            lock (kunciSimpan)
            {
                pembacaanTerakhirDisimpan = DateTime.MinValue;
                persenTerakhirDisimpan = -100;
                binTerakhirDisimpan = -1;
            }
        }

        private async Task JalankanPerintahDenganCooldownAsync(string command)
        {
            if (sedangCooldownPerintah || ditutup || IsDisposed) return;

            bool serialSiap = serial != null && serial.IsOpen;
            bool wifiSiap = timerHttp != null;
            if (!serialSiap && !wifiSiap)
            {
                if (serial != null && !serial.IsOpen)
                {
                    PutusKoneksiOtomatis("Port serial terputus. Hubungkan ulang perangkat.");
                    UI.TampilkanToast(this, "Port serial terputus. Hubungkan ulang perangkat.");
                }
                else
                {
                    PostStatus("Hubungkan perangkat sebelum mengirim perintah.");
                    UI.TampilkanToast(this, "Hubungkan perangkat sebelum mengirim perintah.");
                }
                return;
            }

            sedangCooldownPerintah = true;
            SetTombolPerintahAktif(false);
            Task jedaCooldown = Task.Delay(700);
            try
            {
                await KirimPerintahAsync(command);
                await jedaCooldown;
            }
            finally
            {
                sedangCooldownPerintah = false;
                if (!ditutup && !IsDisposed)
                    SetTombolPerintahAktif(true);
            }
        }

        private void SetTombolPerintahAktif(bool aktif)
        {
            foreach (Button b in tombolPerintah)
            {
                b.Enabled = aktif;
                b.BackColor = aktif ? hijau : Color.FromArgb(165, 185, 175);
                b.Cursor = aktif ? Cursors.Hand : Cursors.WaitCursor;
                b.FlatAppearance.MouseOverBackColor = aktif ? Color.FromArgb(35, 112, 77) : b.BackColor;
                b.FlatAppearance.MouseDownBackColor = aktif ? Color.FromArgb(13, 69, 45) : b.BackColor;
            }
        }

        private void TerapkanIndikatorPerintah(string command)
        {
            if (string.Equals(command, "LOCK", StringComparison.OrdinalIgnoreCase))
                PerbaruiBadgeServo("TERTUTUP", oranye, "Manual • Perintah LOCK dikirim");
            else if (string.Equals(command, "UNLOCK", StringComparison.OrdinalIgnoreCase))
                PerbaruiBadgeServo("TERBUKA", hijau, "Manual • Perintah UNLOCK dikirim");
            else if (string.Equals(command, "AUTO", StringComparison.OrdinalIgnoreCase))
                PerbaruiBadgeServo("MODE AUTO", biru, "Otomatis • Perintah AUTO dikirim");
            else if (string.Equals(command, "BEEP", StringComparison.OrdinalIgnoreCase))
            {
                buzzerTesSampai = DateTime.UtcNow.AddMilliseconds(1200);
                timerBuzzerTes.Stop();
                timerBuzzerTes.Start();
                PerbaruiBadgeBuzzer(true, "Tes Buzzer aktif");
            }
        }

        private async Task KirimPerintahAsync(string command)
        {
            try
            {
                if (serial != null)
                {
                    if (!serial.IsOpen)
                    {
                        PutusKoneksiOtomatis("Koneksi Serial terputus saat mengirim perintah " + command + ".");
                        return;
                    }
                    serial.WriteLine("CMD:" + command);
                    TerapkanIndikatorPerintah(command);
                    PostStatus("Perintah " + command + " dikirim melalui Serial.");
                    UI.TampilkanToast(this, "Perintah " + command + " berhasil dikirim.");
                    return;
                }
                if (timerHttp != null)
                {
                    string ip = string.IsNullOrWhiteSpace(ipTerhubung) ? txtIp.Text.Trim() : ipTerhubung;
                    string response = await GetHttpAsync("http://" + ip + "/cmd?action=" + Uri.EscapeDataString(command));
                    TerapkanIndikatorPerintah(command);
                    PostReading(Deserialize(response));
                    PostStatus("Perintah " + command + " berhasil dijalankan via Wi-Fi.");
                    UI.TampilkanToast(this, "Perintah " + command + " berhasil dikirim.");
                    return;
                }
                PostStatus("Hubungkan perangkat sebelum mengirim perintah.");
            }
            catch (Exception ex)
            {
                string pesanGagal = "Pengiriman perintah " + command + " gagal (perangkat terputus): " + ex.Message;
                PutusKoneksiOtomatis(pesanGagal);
                UI.TampilkanToast(this, "Perintah " + command + " gagal dikirim.");
            }
        }

        private void PostStatus(string message)
        {
            if (ditutup || IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(PostStatus), message); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            if (!ditutup)
            {
                lblPesan.Text = message;
                CatatLog(message);
            }
        }

        private void PostIp(string address)
        {
            if (ditutup || IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(PostIp), address); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
                return;
            }
            if (!ditutup) lblIpPerangkat.Text = "IP: " + address;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ditutup = true;
                timerPulseKoneksi.Stop();
                timerPulseKoneksi.Dispose();
                timerScrollLog.Stop();
                timerScrollLog.Dispose();
                timerBuzzerTes?.Stop();
                timerBuzzerTes?.Dispose();
                timerHttp?.Dispose();
                if (serial != null)
                {
                    serial.DataReceived -= Serial_DataReceived;
                    try { if (serial.IsOpen) serial.Close(); }
                    finally { serial.Dispose(); serial = null; }
                }
            }
            base.Dispose(disposing);
        }
    }
}
