using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public partial class FormMain : Form
    {
        private readonly Color hijau = Color.FromArgb(20, 91, 59);
        private readonly Color hijauMuda = Color.FromArgb(235, 245, 237);
        private readonly Color hijauTerang = Color.FromArgb(46, 204, 113);
        private readonly Color biru = Color.FromArgb(48, 99, 175);
        private readonly Color oranye = Color.FromArgb(225, 139, 32);
        private readonly Color teksGelap = Color.FromArgb(35, 55, 48);
        private readonly Color teksRedup = Color.FromArgb(112, 126, 118);
        private readonly Color borderKartu = Color.FromArgb(220, 230, 224);

        private Panel sidebar, header, contentPanel;
        private PictureBox picLogo;
        private Label lblNamaAplikasi, lblSubAplikasi, lblMenuCaption;
        private Label lblJudul, lblJam, lblUser, lblRole, lblAvatar;
        private Button btnHamburger;
        private MenuButton btnBeranda, btnMonitoring, btnData, btnLaporan, btnHardware, btnLogout;
        private Timer jam;
        private readonly ToolTip tip = new ToolTip();
        private readonly CultureInfo budaya = new CultureInfo("id-ID");
        private readonly Timer timerBerandaMotion = new Timer { Interval = 16 };
        private readonly List<ParameterEntrance> parameterEntrance = new List<ParameterEntrance>();
        private readonly List<HoverArrow> hoverArrows = new List<HoverArrow>();
        private int waktuAnimasiBeranda;

        private bool sidebarLipat = false;

        private readonly string namaUser;
        private readonly UserRole peran;

        // Dashboard dipakai ulang, bukan dibuat setiap kali klik menu.
        private Form1 dashboard;
        private MouseWheelMessageFilter wheelFilter;

        public FormMain() : this("Pengguna", UserRole.Operator) { }

        public FormMain(string namaUser) : this(namaUser, UserRole.Operator) { }

        public FormMain(string namaUser, UserRole peran)
        {
            InitializeComponent();
            this.peran = peran;
            timerBerandaMotion.Tick += TimerBerandaMotion_Tick;
            FormClosed += (s, e) => timerBerandaMotion.Dispose();

            if (string.IsNullOrWhiteSpace(namaUser)) namaUser = "Pengguna";
            else namaUser = namaUser.Trim();
            this.namaUser = char.ToUpper(namaUser[0]) + namaUser.Substring(1);

            BuatTampilan();
            TampilkanBeranda();
        }

        // ===================================================
        //  KERANGKA: SIDEBAR + HEADER + AREA KONTEN
        // ===================================================
        private void BuatTampilan()
        {
            SuspendLayout();

            Text = "Smart Trash Bin";
            AppBrand.TerapkanIkonForm(this); // Ikon pojok kiri atas & Taskbar seragam
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1200, 750);
            MinimumSize = new Size(950, 600);
            BackColor = hijauMuda;
            Font = new Font("Segoe UI", 10F);

            // ---------- AREA KANAN ----------
            Panel areaKanan = new Panel { Dock = DockStyle.Fill, BackColor = hijauMuda };
            Controls.Add(areaKanan);

            header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };
            header.Paint += (s, e) =>
            {
                using (Pen p = new Pen(borderKartu))
                    e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            areaKanan.Controls.Add(header);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = hijauMuda,
                AutoScroll = true,
                AutoScrollMargin = new Size(0, 24),
                Padding = Padding.Empty
            };
            areaKanan.Controls.Add(contentPanel);
            contentPanel.BringToFront(); // Fill harus paling depan agar di-dock terakhir
            contentPanel.Resize += (s, e) => SesuaikanHalamanAktif();
            contentPanel.Click += (s, e) => contentPanel.Focus();

            wheelFilter = new MouseWheelMessageFilter(this, contentPanel);
            Application.AddMessageFilter(wheelFilter);

            // Isi header
            btnHamburger = new Button
            {
                Text = "\uE700",
                Font = new Font(UI.IconFont, 16F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = hijau,
                Size = new Size(48, 48),
                Location = new Point(14, 12),
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            btnHamburger.FlatAppearance.BorderSize = 0;
            btnHamburger.FlatAppearance.MouseOverBackColor = hijauMuda;
            btnHamburger.Click += BtnHamburger_Click;
            header.Controls.Add(btnHamburger);

            lblJudul = new Label
            {
                Text = "Beranda",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = hijau,
                AutoSize = true,
                Location = new Point(74, 20)
            };
            header.Controls.Add(lblJudul);

            lblAvatar = new Label
            {
                Text = namaUser.Substring(0, 1),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = hijau,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(42, 42)
            };
            UI.Lingkaran(lblAvatar);
            header.Controls.Add(lblAvatar);

            lblUser = new Label
            {
                Text = namaUser,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = teksGelap,
                AutoSize = true
            };
            header.Controls.Add(lblUser);

            lblRole = new Label
            {
                Text = "● " + Auth.NamaPeran(peran),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = peran == UserRole.Admin ? Color.FromArgb(35, 139, 91) : biru,
                AutoSize = true
            };
            header.Controls.Add(lblRole);

            lblJam = new Label
            {
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = teksRedup,
                AutoSize = true
            };
            header.Controls.Add(lblJam);

            header.Resize += (s, e) => PosisiHeader();
            jam = new Timer { Interval = 1000 };
            jam.Tick += (s, e) => PerbaruiJam();
            jam.Start();
            PerbaruiJam();

            // ---------- SIDEBAR ----------
            sidebar = new Panel { Dock = DockStyle.Left, Width = 240, BackColor = hijau };
            Controls.Add(sidebar);
            areaKanan.BringToFront();

            picLogo = new PictureBox
            {
                Image = AppBrand.GambarLogo(46, denganBackgroundKotak: false),
                SizeMode = PictureBoxSizeMode.CenterImage,
                BackColor = Color.Transparent
            };
            sidebar.Controls.Add(picLogo);

            lblNamaAplikasi = new Label
            {
                Text = "Smart Trash Bin",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(68, 22, 165, 28)
            };
            sidebar.Controls.Add(lblNamaAplikasi);

            lblSubAplikasi = new Label
            {
                Text = "Monitoring System",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(190, 230, 205),
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(69, 49, 165, 20)
            };
            sidebar.Controls.Add(lblSubAplikasi);

            lblMenuCaption = new Label
            {
                Text = "MENU UTAMA",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(140, 195, 165),
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(24, 98, 180, 20)
            };
            sidebar.Controls.Add(lblMenuCaption);

            btnBeranda = BuatMenu("\uE80F", "Beranda", 124);
            btnMonitoring = BuatMenu("\uE7F4", "Monitoring", 180);
            btnData = BuatMenu("\uE74D", "Data Tempat Sampah", 236);
            btnLaporan = BuatMenu("\uE8A5", "Laporan", 292);
            btnHardware = BuatMenu("\uE839", "Hardware IoT", 348);

            // Hanya Admin boleh akses menu Data Tempat Sampah
            btnData.Visible = Auth.Bisa(peran, Izin.KelolaData);
            btnData.Enabled = Auth.Bisa(peran, Izin.KelolaData);
            btnLaporan.Visible = true;
            btnLaporan.Enabled = true;

            btnBeranda.Click += (s, e) => TampilkanBeranda();
            btnMonitoring.Click += (s, e) => TampilkanMonitoring();
            btnData.Click += (s, e) => TampilkanData();
            btnLaporan.Click += (s, e) => TampilkanLaporan();
            btnHardware.Click += (s, e) => TampilkanHardwareIoT();

            btnLogout = new MenuButton
            {
                Ikon = "\uE7E8",
                Judul = "Logout",
                WarnaLatar = hijau,
                Dock = DockStyle.Bottom,
                Height = 60
            };
            btnLogout.Visible = true;
            btnLogout.Enabled = true;
            btnLogout.Click += BtnLogout_Click;
            sidebar.Controls.Add(btnLogout);

            TerapkanSidebar();
            PosisiHeader();
            ResumeLayout(true);
        }

        private MenuButton BuatMenu(string ikon, string judul, int y)
        {
            MenuButton b = new MenuButton
            {
                Ikon = ikon,
                Judul = judul,
                WarnaLatar = hijau,
                Location = new Point(0, y),
                Size = new Size(240, 52),
                Enabled = true,
                Visible = true
            };
            sidebar.Controls.Add(b);
            return b;
        }

        private void TerapkanSidebar()
        {
            int lebar = sidebarLipat ? 76 : 240;
            sidebar.Width = lebar;

            MenuButton[] menu = { btnBeranda, btnMonitoring, btnData, btnLaporan, btnHardware };
            foreach (MenuButton b in menu)
            {
                b.Lipat = sidebarLipat;
                b.Width = lebar;
                tip.SetToolTip(b, sidebarLipat ? b.Judul : "");
            }
            btnLogout.Lipat = sidebarLipat;
            tip.SetToolTip(btnLogout, sidebarLipat ? "Logout" : "");

            lblNamaAplikasi.Visible = !sidebarLipat;
            lblSubAplikasi.Visible = !sidebarLipat;
            lblMenuCaption.Visible = !sidebarLipat;

            picLogo.Bounds = sidebarLipat
                ? new Rectangle(0, 20, lebar, 52)
                : new Rectangle(14, 20, 52, 52);
        }

        private void SetAktif(MenuButton aktif)
        {
            MenuButton[] menu = { btnBeranda, btnMonitoring, btnData, btnLaporan, btnHardware };
            foreach (MenuButton b in menu) b.Aktif = (b == aktif);
        }

        private void PosisiHeader()
        {
            lblAvatar.Location = new Point(header.Width - 24 - lblAvatar.Width, 15);

            int lebarNama = Math.Max(lblUser.Width, lblRole.Width);
            int xNama = lblAvatar.Left - 12 - lebarNama;
            lblUser.Location = new Point(xNama + lebarNama - lblUser.Width, 15);
            lblRole.Location = new Point(xNama + lebarNama - lblRole.Width, 36);

            lblJam.Location = new Point(xNama - 28 - lblJam.Width, 26);
            lblJam.Visible = lblJam.Left > lblJudul.Right + 16;
        }

        private void PerbaruiJam()
        {
            string format = (header != null && header.Width < 860)
                ? "dd/MM/yyyy  •  HH:mm:ss"
                : "dddd, dd MMMM yyyy  •  HH:mm:ss";
            lblJam.Text = DateTime.Now.ToString(format, budaya);
            if (header != null) PosisiHeader();
        }

        private void BtnHamburger_Click(object sender, EventArgs e)
        {
            sidebarLipat = !sidebarLipat;
            TerapkanSidebar();
        }

        // ===================================================
        //  HALAMAN
        // ===================================================
        private void BersihkanKonten()
        {
            timerBerandaMotion.Stop();
            contentPanel.Padding = new Padding(24, 20, 24, 16); // default untuk halaman biasa

            // Lepas dashboard (jangan di-dispose), hapus kontrol lain.
            for (int i = contentPanel.Controls.Count - 1; i >= 0; i--)
            {
                Control k = contentPanel.Controls[i];
                if (k == dashboard)
                    contentPanel.Controls.RemoveAt(i);
                else
                    k.Dispose();
            }
        }

        private void TampilkanBeranda()
        {
            BersihkanKonten();
            parameterEntrance.Clear();
            hoverArrows.Clear();
            waktuAnimasiBeranda = 0;
            lblJudul.Text = "Beranda";
            SetAktif(btnBeranda);
            contentPanel.Padding = Padding.Empty;
            contentPanel.AutoScrollPosition = Point.Empty;

            Panel scrollBeranda = new Panel
            {
                Dock = DockStyle.Top,
                Height = 542,
                BackColor = hijauMuda,
                Padding = new Padding(24, 20, 24, 16)
            };
            contentPanel.Controls.Add(scrollBeranda);

            // Susunan responsif: banner -> kartu menu -> judul -> parameter sistem
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 316,
                BackColor = hijauMuda,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0, 18, 0, 0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 154));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

            scrollBeranda.Controls.Add(grid);
            scrollBeranda.Controls.Add(BuatBanner()); // dock Top
            grid.BringToFront();

            // Kartu menu sesuai hak akses
            List<Control> kartu = new List<Control>();
            kartu.Add(BuatKartu("\uE7F4", hijau, "Monitoring",
                "Pantau kapasitas, jarak sensor, dan status tempat sampah secara langsung.",
                TampilkanMonitoring));

            kartu.Add(BuatKartu("\uE74D", biru, "Data Tempat Sampah",
                "Kelola data master tempat sampah.", TampilkanData));
            kartu.Add(BuatKartu("\uE8A5", oranye, "Laporan",
                "Tinjau dan ekspor riwayat monitoring.", TampilkanLaporan));

            grid.Controls.Add(BuatBaris(kartu.ToArray()), 0, 0);

            grid.Controls.Add(new Label
            {
                Text = "Parameter Sistem",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = teksGelap,
                BackColor = hijauMuda,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 0, 0, 10),
                Margin = Padding.Empty
            }, 0, 1);

            grid.Controls.Add(BuatBaris(new Control[]
            {
                BuatChip("Tinggi Tempat Sampah", "40 cm", hijau),
                BuatChip("Alarm Aktif Mulai", "≥ 70 %", oranye),
                BuatChip("Status Penuh Mulai", "≥ 90 %", Color.FromArgb(199, 59, 59))
            }), 0, 2);

            scrollBeranda.Tag = 542;
            SesuaikanHalamanAktif();
            PasangFokusScroll(scrollBeranda);
            SiapkanAnimasiParameter();
        }

        // Baris dengan kolom sama lebar; item mengisi kolomnya
        private TableLayoutPanel BuatBaris(Control[] item)
        {
            int n = item.Length;
            TableLayoutPanel baris = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = hijauMuda,
                ColumnCount = n,
                RowCount = 1,
                Margin = Padding.Empty
            };
            baris.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            for (int i = 0; i < n; i++)
            {
                baris.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / n));
                item[i].Dock = DockStyle.Fill;
                item[i].Margin = new Padding(0, 0, i < n - 1 ? 16 : 0, 0);
                baris.Controls.Add(item[i], i, 0);
            }
            return baris;
        }

        private RoundedPanel BuatBanner()
        {
            RoundedPanel banner = new RoundedPanel
            {
                Dock = DockStyle.Top,
                Height = 176,
                Radius = 18,
                Fill = hijau,
                Border = hijau
            };

            banner.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, banner.Width - 1, banner.Height - 1);
                using (GraphicsPath p = UI.RoundRect(r, 18))
                {
                    g.SetClip(p);
                    using (LinearGradientBrush br = new LinearGradientBrush(
                        r, Color.FromArgb(13, 79, 49), Color.FromArgb(30, 140, 85), 0f))
                        g.FillRectangle(br, r);

                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
                    {
                        g.FillEllipse(b1, r.Right - 260, -90, 320, 320);
                        g.FillEllipse(b1, r.Right - 150, 70, 240, 240);
                    }
                    using (Font f = new Font("Segoe UI Symbol", 70F))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                        g.DrawString("♻", f, b2, r.Right - 220, 34);
                    g.ResetClip();
                }
            };

            banner.Controls.Add(new Label
            {
                Text = "Selamat Datang, " + namaUser + "!",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(30, 16)
            });

            banner.Controls.Add(new Label
            {
                Text = "Pantau Kapasitas Real-Time, Cegah Sampah Meluap.",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(165, 243, 195),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(32, 58)
            });

            banner.Controls.Add(new Label
            {
                Text = "Sistem Monitoring Tempat Sampah Berbasis IoT. Pilih menu Monitoring untuk membuka dashboard.",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(220, 245, 230),
                BackColor = Color.Transparent,
                AutoSize = false,
                Size = new Size(440, 38),
                Location = new Point(32, 82)
            });

            Button buka = new Button
            {
                Text = "Buka Monitoring  →",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = hijau,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Size = new Size(190, 40),
                Location = new Point(32, 122),
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false
            };
            buka.FlatAppearance.BorderSize = 0;
            buka.Click += (s, e) => TampilkanMonitoring();
            UI.Bulatkan(buka, 10);
            banner.Controls.Add(buka);

            Label labelPeran = new Label
            {
                Text = "Login sebagai: " + Auth.NamaPeran(peran),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(25, 120, 75),
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(220, 28),
                Location = new Point(238, 128)
            };
            UI.Bulatkan(labelPeran, 14);
            banner.Controls.Add(labelPeran);

            return banner;
        }

        private RoundedPanel BuatKartu(string ikon, Color warna, string judul,
            string deskripsi, Action aksi)
        {
            RoundedPanel k = new RoundedPanel
            {
                Size = new Size(330, 150),
                Border = borderKartu
            };

            Label ic = new Label
            {
                Text = ikon,
                Font = new Font(UI.IconFont, 17F),
                ForeColor = warna,
                BackColor = UI.Tint(warna),
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(20, 18, 48, 48)
            };
            UI.Lingkaran(ic);
            k.Controls.Add(ic);

            k.Controls.Add(new Label
            {
                Text = judul,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = teksGelap,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                Bounds = new Rectangle(80, 29, 230, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            k.Controls.Add(new Label
            {
                Text = deskripsi,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = teksRedup,
                BackColor = Color.Transparent,
                Bounds = new Rectangle(20, 76, 290, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            k.Controls.Add(new Label
            {
                Text = "Buka  ",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = warna,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 120)
            });
            Label panah = new Label
            {
                Text = "→",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = warna,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(58, 120)
            };
            k.Controls.Add(panah);
            HoverArrow animasiPanah = new HoverArrow { Label = panah, XAwal = panah.Left, XTarget = panah.Left };
            hoverArrows.Add(animasiPanah);

            // Seluruh kartu bisa diklik + efek hover
            Color borderAwal = k.Border;
            Action<Control> pasang = null;
            pasang = c =>
            {
                c.Cursor = Cursors.Hand;
                c.Click += (s, e) => aksi();
                c.MouseEnter += (s, e) =>
                {
                    k.Border = warna;
                    k.Invalidate();
                    AturTargetPanah(animasiPanah, true);
                };
                c.MouseLeave += (s, e) =>
                {
                    if (!k.ClientRectangle.Contains(k.PointToClient(Cursor.Position)))
                    {
                        k.Border = borderAwal;
                        k.Invalidate();
                        AturTargetPanah(animasiPanah, false);
                    }
                };
                foreach (Control anak in c.Controls) pasang(anak);
            };
            pasang(k);

            return k;
        }

        private RoundedPanel BuatChip(string judul, string nilai, Color aksen)
        {
            RoundedPanel chip = new RoundedPanel
            {
                Size = new Size(240, 84),
                Radius = 12,
                Accent = aksen
            };
            Label labelJudul = new Label
            {
                Text = judul,
                Font = new Font("Segoe UI", 9F),
                ForeColor = teksRedup,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 14)
            };
            Label labelNilai = new Label
            {
                Text = nilai,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = aksen,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 34)
            };
            chip.Controls.Add(labelJudul);
            chip.Controls.Add(labelNilai);
            parameterEntrance.Add(new ParameterEntrance
            {
                Judul = labelJudul,
                Nilai = labelNilai,
                WarnaJudul = teksRedup,
                WarnaNilai = aksen,
                PosisiJudul = labelJudul.Location,
                PosisiNilai = labelNilai.Location
            });
            return chip;
        }

        private void SiapkanAnimasiParameter()
        {
            for (int i = 0; i < parameterEntrance.Count; i++)
                AturKemajuanParameter(parameterEntrance[i], UI.ReducedMotion ? 1f : 0f);
            if (!UI.ReducedMotion && parameterEntrance.Count > 0) timerBerandaMotion.Start();
        }

        private void TimerBerandaMotion_Tick(object sender, EventArgs e)
        {
            waktuAnimasiBeranda += timerBerandaMotion.Interval;
            bool masihBerjalan = false;
            for (int i = 0; i < parameterEntrance.Count; i++)
            {
                float t = Math.Max(0, Math.Min(1, (waktuAnimasiBeranda - i * 110) / 420f));
                float eased = 1f - (float)Math.Pow(1f - t, 3);
                AturKemajuanParameter(parameterEntrance[i], eased);
                if (t < 1f) masihBerjalan = true;
            }
            foreach (HoverArrow panah in hoverArrows)
            {
                int tujuan = panah.XTarget;
                if (panah.Label.Left != tujuan)
                {
                    int langkah = Math.Sign(tujuan - panah.Label.Left) * Math.Min(2, Math.Abs(tujuan - panah.Label.Left));
                    panah.Label.Left += langkah;
                    masihBerjalan = true;
                }
            }
            if (!masihBerjalan) timerBerandaMotion.Stop();
        }

        private static void AturKemajuanParameter(ParameterEntrance item, float kemajuan)
        {
            item.Judul.Location = new Point(item.PosisiJudul.X, item.PosisiJudul.Y + (int)Math.Round((1f - kemajuan) * 8));
            item.Nilai.Location = new Point(item.PosisiNilai.X, item.PosisiNilai.Y + (int)Math.Round((1f - kemajuan) * 8));
            item.Judul.ForeColor = CampurWarna(item.WarnaJudul, item.Judul.Parent.BackColor, kemajuan);
            item.Nilai.ForeColor = CampurWarna(item.WarnaNilai, item.Nilai.Parent.BackColor, kemajuan);
        }

        private static Color CampurWarna(Color warna, Color latar, float kemajuan)
        {
            int p = Math.Max(0, Math.Min(255, (int)Math.Round(kemajuan * 255)));
            return Color.FromArgb(
                latar.R + (warna.R - latar.R) * p / 255,
                latar.G + (warna.G - latar.G) * p / 255,
                latar.B + (warna.B - latar.B) * p / 255);
        }

        private void AturTargetPanah(HoverArrow panah, bool hover)
        {
            panah.XTarget = panah.XAwal + (hover ? 5 : 0);
            if (UI.ReducedMotion)
                panah.Label.Left = panah.XTarget;
            else if (!timerBerandaMotion.Enabled)
                timerBerandaMotion.Start();
        }

        private sealed class ParameterEntrance
        {
            public Label Judul;
            public Label Nilai;
            public Color WarnaJudul;
            public Color WarnaNilai;
            public Point PosisiJudul;
            public Point PosisiNilai;
        }

        private sealed class HoverArrow
        {
            public Label Label;
            public int XAwal;
            public int XTarget;
        }

        private void TampilkanMonitoring()
        {
            BersihkanKonten();
            lblJudul.Text = "Monitoring Smart Trash Bin";
            SetAktif(btnMonitoring);
            contentPanel.Padding = Padding.Empty; // dashboard mengatur margin-nya sendiri
            contentPanel.AutoScrollPosition = Point.Empty;

            bool sudahDibuat = dashboard != null && !dashboard.IsDisposed;
            if (!sudahDibuat)
            {
                dashboard = new Form1(peran, namaUser);
                dashboard.TopLevel = false;
                dashboard.FormBorderStyle = FormBorderStyle.None;
                dashboard.StartPosition = FormStartPosition.Manual;
            }

            if (dashboard.Parent != null && dashboard.Parent != contentPanel)
                dashboard.Parent.Controls.Remove(dashboard);

            dashboard.SuspendLayout();
            dashboard.MinimumSize = Size.Empty;
            dashboard.MaximumSize = Size.Empty;
            dashboard.Dock = DockStyle.Top;
            dashboard.Width = contentPanel.ClientSize.Width;

            if (dashboard.Parent != contentPanel)
                contentPanel.Controls.Add(dashboard);

            dashboard.ResumeLayout(true);
            dashboard.Show();
            dashboard.BringToFront();
            AturDashboard();

            if (sudahDibuat)
                dashboard.MuatUlangData();
            else
                PasangFokusScroll(dashboard);
        }

        // Dashboard menyesuaikan lebar contentPanel dan tinggi konten agar scrollbar induk berfungsi
        private void AturDashboard()
        {
            if (dashboard != null && !dashboard.IsDisposed && dashboard.Parent == contentPanel)
                dashboard.SesuaikanUkuranKonten();
        }

        private void SesuaikanHalamanAktif()
        {
            if (contentPanel == null || contentPanel.IsDisposed) return;

            AturDashboard();

            foreach (Control c in contentPanel.Controls)
            {
                if (c == dashboard || c.IsDisposed) continue;
                if (c is PageData pd) pd.SesuaikanUkuranKonten();
                else if (c is PageLaporan pl) pl.SesuaikanUkuranKonten();
                else if (c is PageHardwareIoT pi) pi.SesuaikanUkuranKonten();
                else if (c.Tag is int minH)
                {
                    int targetH = Math.Max(contentPanel.ClientSize.Height, minH);
                    if (c.Height != targetH) c.Height = targetH;
                }
            }
        }

        // Menampilkan UserControl halaman dengan Dock.Top agar scrollbar contentPanel aktif otomatis
        private void TampilkanHalaman(string judul, MenuButton menu, Control halaman)
        {
            BersihkanKonten();
            lblJudul.Text = judul;
            SetAktif(menu);
            contentPanel.Padding = Padding.Empty;
            contentPanel.AutoScrollPosition = Point.Empty;

            halaman.Dock = DockStyle.Top;
            contentPanel.Controls.Add(halaman);
            halaman.BringToFront();
            SesuaikanHalamanAktif();
            PasangFokusScroll(halaman);
        }

        private void PasangFokusScroll(Control root)
        {
            if (root == null || root.IsDisposed) return;
            if (!(root is TextBoxBase) && !(root is ComboBox) && !(root is DataGridView) &&
                !(root is ListBox) && !(root is ButtonBase) && !(root is NumericUpDown) &&
                !(root is DateTimePicker))
            {
                root.MouseDown -= FokusKontenSaatKlik;
                root.MouseDown += FokusKontenSaatKlik;
            }
            foreach (Control anak in root.Controls)
                PasangFokusScroll(anak);
        }

        private void FokusKontenSaatKlik(object sender, MouseEventArgs e)
        {
            if (contentPanel != null && !contentPanel.IsDisposed && contentPanel.CanFocus)
                contentPanel.Focus();
        }

        private void TampilkanData()
        {
            // Cek hak akses: hanya Admin boleh kelola data
            if (!Auth.Bisa(peran, Izin.KelolaData))
            {
                TampilkanInfo("Akses Terbatas",
                    "Fitur \"Data Tempat Sampah\" hanya tersedia untuk Administrator.\n\n" +
                    "Hubungi administrator untuk membuat atau mengubah data tempat sampah.",
                    "\uE711",
                    btnData);
                return;
            }

            TampilkanHalaman("Data Tempat Sampah", btnData, new PageData(namaUser, peran));
        }

        private void TampilkanLaporan()
        {
            TampilkanHalaman("Laporan", btnLaporan, new PageLaporan());
        }

        private void TampilkanHardwareIoT()
        {
            // Hindari membuang PageHardwareIoT jika pengguna mengklik ulang menu yang sama saat perangkat terhubung
            if (contentPanel.Controls.Count == 1 && contentPanel.Controls[0] is PageHardwareIoT)
            {
                lblJudul.Text = "Hardware IoT";
                SetAktif(btnHardware);
                return;
            }
            TampilkanHalaman("Hardware IoT", btnHardware, new PageHardwareIoT());
        }

        private void TampilkanInfo(string judul, string pesan, string ikon, MenuButton menu)
        {
            BersihkanKonten();
            lblJudul.Text = judul;
            SetAktif(menu);

            TableLayoutPanel tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                BackColor = hijauMuda
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            RoundedPanel kartu = new RoundedPanel
            {
                Size = new Size(520, 310),
                Anchor = AnchorStyles.None,
                Radius = 18
            };

            Label ic = new Label
            {
                Text = ikon,
                Font = new Font(UI.IconFont, 30F),
                ForeColor = hijau,
                BackColor = UI.Tint(hijau),
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle((520 - 90) / 2, 36, 90, 90)
            };
            UI.Lingkaran(ic);
            kartu.Controls.Add(ic);

            kartu.Controls.Add(new Label
            {
                Text = judul,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = hijau,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(0, 138, 520, 40)
            });

            kartu.Controls.Add(new Label
            {
                Text = pesan,
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = teksRedup,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.TopCenter,
                Bounds = new Rectangle(50, 184, 420, 48)
            });

            Button kembali = new Button
            {
                Text = "Kembali ke Beranda",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = hijau,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Size = new Size(200, 42),
                Location = new Point((520 - 200) / 2, 244),
                UseVisualStyleBackColor = false
            };
            kembali.FlatAppearance.BorderSize = 0;
            kembali.Click += (s, e) => TampilkanBeranda();
            UI.Bulatkan(kembali, 10);
            kartu.Controls.Add(kembali);

            tbl.Controls.Add(kartu, 0, 0);
            contentPanel.Controls.Add(tbl);
        }

        // ===================================================
        //  LOGOUT
        // ===================================================
        private void BtnLogout_Click(object sender, EventArgs e)
        {
            bool ya = Notif.Konfirmasi(this, "Konfirmasi Logout",
                "Apakah kamu yakin ingin keluar dari aplikasi?",
                "Ya, Logout", "Batal", NotifType.Tanya);

            if (ya)
            {
                DialogResult = DialogResult.Retry;
                Close();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (wheelFilter != null)
            {
                Application.RemoveMessageFilter(wheelFilter);
                wheelFilter = null;
            }
            if (jam != null) { jam.Stop(); jam.Dispose(); jam = null; }
            tip.Dispose();

            if (dashboard != null)
            {
                dashboard.Dispose();
                dashboard = null;
            }

            base.OnFormClosed(e);
        }
    }

    internal sealed class MouseWheelMessageFilter : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private readonly Form owner;
        private readonly Panel scrollPanel;
        private bool forwarding;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point pt);

        public MouseWheelMessageFilter(Form owner, Panel scrollPanel)
        {
            this.owner = owner;
            this.scrollPanel = scrollPanel;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || forwarding) return false;
            if (owner.IsDisposed || scrollPanel.IsDisposed || !scrollPanel.Visible) return false;
            if (Form.ActiveForm != owner || !scrollPanel.VerticalScroll.Visible) return false;

            Point pos = Cursor.Position;
            Rectangle area = scrollPanel.RectangleToScreen(scrollPanel.ClientRectangle);
            if (!area.Contains(pos)) return false;

            Control hovered = Control.FromHandle(WindowFromPoint(pos));
            if (hovered is ComboBox) return false;
            if (hovered is DataGridView dgv && dgv.DisplayedRowCount(false) < dgv.Rows.Count) return false;
            if (hovered is ListBox lb && lb.Items.Count * Math.Max(1, lb.ItemHeight) > lb.ClientSize.Height) return false;

            forwarding = true;
            try
            {
                SendMessage(scrollPanel.Handle, WM_MOUSEWHEEL, m.WParam, m.LParam);
            }
            finally
            {
                forwarding = false;
            }
            return true;
        }
    }

    // Tombol menu sidebar: ikon + teks + penanda menu aktif
    public class MenuButton : Button
    {
        private bool aktif, lipat, hover;

        public string Ikon { get; set; } = "";
        public string Judul { get; set; } = "";
        public Color WarnaLatar { get; set; } = Color.FromArgb(20, 91, 59);

        public bool Aktif { get { return aktif; } set { aktif = value; Invalidate(); } }
        public bool Lipat { get { return lipat; } set { lipat = value; Invalidate(); } }

        public MenuButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(WarnaLatar);

            if (aktif || hover)
            {
                using (GraphicsPath p = UI.RoundRect(new Rectangle(8, 4, Width - 16, Height - 8), 10))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(aktif ? 55 : 25, 255, 255, 255)))
                    g.FillPath(br, p);
            }

            if (aktif)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(46, 204, 113)))
                    g.FillRectangle(br, 0, 12, 4, Height - 24);
            }

            Color warnaTeks = aktif ? Color.White : Color.FromArgb(210, 235, 220);
            using (SolidBrush teks = new SolidBrush(warnaTeks))
            using (Font fi = new Font(UI.IconFont, 14F))
            using (Font ft = new Font("Segoe UI", 10.5F, aktif ? FontStyle.Bold : FontStyle.Regular))
            using (StringFormat sf = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Alignment = StringAlignment.Center
            })
            {
                if (lipat)
                {
                    g.DrawString(Ikon, fi, teks, new RectangleF(0, 0, Width, Height), sf);
                }
                else
                {
                    g.DrawString(Ikon, fi, teks, new RectangleF(14, 0, 40, Height), sf);
                    sf.Alignment = StringAlignment.Near;
                    g.DrawString(Judul, ft, teks, new RectangleF(62, 0, Width - 66, Height), sf);
                }
            }
        }
    }
}