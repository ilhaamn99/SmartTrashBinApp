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
        private Label lblLogo, lblNamaAplikasi, lblSubAplikasi, lblMenuCaption;
        private Label lblJudul, lblJam, lblUser, lblRole, lblAvatar;
        private Button btnHamburger;
        private MenuButton btnBeranda, btnMonitoring, btnData, btnLaporan, btnLogout;
        private Timer jam;
        private readonly ToolTip tip = new ToolTip();
        private readonly CultureInfo budaya = new CultureInfo("id-ID");

        private bool sidebarLipat = false;
        // Saklar fitur: false = menu Monitoring hanya menampilkan halaman kosong
        // (fokus presentasi Pertemuan 6). Ubah ke true saat masuk tahap Dashboard.
        private static readonly bool MonitoringAktif = true;

        // Saklar halaman lain: false = tampilkan halaman kosong "segera hadir"
        private static readonly bool DataAktif = true;
        private static readonly bool LaporanAktif = true;

        private readonly string namaUser;
        private readonly UserRole peran;

        // Dashboard dipakai ulang, bukan dibuat setiap kali klik menu.
        private Form1 dashboard;

        public FormMain() : this("Pengguna", UserRole.Operator) { }

        public FormMain(string namaUser) : this(namaUser, UserRole.Operator) { }

        public FormMain(string namaUser, UserRole peran)
        {
            InitializeComponent();
            this.peran = peran;

            if (string.IsNullOrWhiteSpace(namaUser)) namaUser = "Pengguna";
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
                Padding = new Padding(24, 20, 24, 16)
            };
            areaKanan.Controls.Add(contentPanel);
            contentPanel.BringToFront(); // Fill harus paling depan agar di-dock terakhir
            contentPanel.Resize += (s, e) => AturDashboard();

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

            lblLogo = new Label
            {
                Text = "♻",
                Font = new Font("Segoe UI Symbol", 26F),
                ForeColor = hijauTerang,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };
            sidebar.Controls.Add(lblLogo);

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

            // Menu yang tidak boleh diakses peran ini disembunyikan
            bool bolehData = Auth.Bisa(peran, Izin.KelolaData);
            btnData.Visible = bolehData;
            btnLaporan.Visible = Auth.Bisa(peran, Izin.LihatLaporan);
            btnLaporan.Top = bolehData ? 292 : 236;

            btnBeranda.Click += (s, e) => TampilkanBeranda();
            btnMonitoring.Click += (s, e) => TampilkanMonitoring();
            btnData.Click += (s, e) => TampilkanData();
            btnLaporan.Click += (s, e) => TampilkanLaporan();

            btnLogout = new MenuButton
            {
                Ikon = "\uE7E8",
                Judul = "Logout",
                WarnaLatar = hijau,
                Dock = DockStyle.Bottom,
                Height = 60
            };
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
                Size = new Size(240, 52)
            };
            sidebar.Controls.Add(b);
            return b;
        }

        private void TerapkanSidebar()
        {
            int lebar = sidebarLipat ? 76 : 240;
            sidebar.Width = lebar;

            MenuButton[] menu = { btnBeranda, btnMonitoring, btnData, btnLaporan };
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

            lblLogo.Bounds = sidebarLipat
                ? new Rectangle(0, 20, lebar, 52)
                : new Rectangle(14, 20, 52, 52);
        }

        private void SetAktif(MenuButton aktif)
        {
            MenuButton[] menu = { btnBeranda, btnMonitoring, btnData, btnLaporan };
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
        }

        private void PerbaruiJam()
        {
            lblJam.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy  •  HH:mm:ss", budaya);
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
            lblJudul.Text = "Beranda";
            SetAktif(btnBeranda);

            // Susunan tetap tanpa scroll: kartu menu -> judul -> parameter sistem
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = hijauMuda,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(0, 20, 0, 0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            contentPanel.Controls.Add(grid);
            contentPanel.Controls.Add(BuatBanner()); // dock Top
            grid.BringToFront();

            // Kartu menu sesuai hak akses
            List<Control> kartu = new List<Control>();
            kartu.Add(BuatKartu("\uE7F4", hijau, "Monitoring",
                "Pantau kapasitas, jarak sensor, dan status tempat sampah secara langsung.",
                TampilkanMonitoring));

            if (Auth.Bisa(peran, Izin.KelolaData))
                kartu.Add(BuatKartu("\uE74D", biru, "Data Tempat Sampah",
                    "Pengelolaan data tempat sampah akan dikembangkan pada tahap CRUD.",
                    TampilkanData));

            if (Auth.Bisa(peran, Izin.LihatLaporan))
                kartu.Add(BuatKartu("\uE8A5", oranye, "Laporan",
                    "Pembuatan laporan riwayat monitoring akan dikembangkan kemudian.",
                    TampilkanLaporan));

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
                Height = 160,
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
                        g.DrawString("♻", f, b2, r.Right - 220, 28);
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
                Location = new Point(30, 18)
            });

            banner.Controls.Add(new Label
            {
                Text = "Sistem Monitoring Tempat Sampah Berbasis IoT.\n" +
                       "Pilih menu Monitoring untuk membuka dashboard.",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(220, 245, 230),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(32, 62)
            });

            Button buka = new Button
            {
                Text = "Buka Monitoring  →",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = hijau,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Size = new Size(190, 42),
                Location = new Point(32, 106),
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
                Location = new Point(240, 113)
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
                Text = "Buka  →",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = warna,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 120)
            });

            // Seluruh kartu bisa diklik + efek hover
            Color borderAwal = k.Border;
            Action<Control> pasang = null;
            pasang = c =>
            {
                c.Cursor = Cursors.Hand;
                c.Click += (s, e) => aksi();
                c.MouseEnter += (s, e) => { k.Border = warna; k.Invalidate(); };
                c.MouseLeave += (s, e) =>
                {
                    if (!k.ClientRectangle.Contains(k.PointToClient(Cursor.Position)))
                    {
                        k.Border = borderAwal;
                        k.Invalidate();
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
            chip.Controls.Add(new Label
            {
                Text = judul,
                Font = new Font("Segoe UI", 9F),
                ForeColor = teksRedup,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 14)
            });
            chip.Controls.Add(new Label
            {
                Text = nilai,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = aksen,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 34)
            });
            return chip;
        }

        private void TampilkanMonitoring()
        {
            if (!MonitoringAktif)
            {
                TampilkanInfo("Monitoring",
                    "Halaman dashboard monitoring akan dikembangkan pada tahap Dashboard.",
                    "\uE7F4", btnMonitoring);
                return;
            }

            BersihkanKonten();
            lblJudul.Text = "Monitoring Smart Trash Bin";
            SetAktif(btnMonitoring);
            contentPanel.Padding = Padding.Empty; // dashboard mengatur margin-nya sendiri

            if (dashboard == null || dashboard.IsDisposed)
            {
                dashboard = new Form1(peran);
                dashboard.TopLevel = false;
                dashboard.FormBorderStyle = FormBorderStyle.None;
                dashboard.StartPosition = FormStartPosition.Manual;
            }

            if (dashboard.Parent != null && dashboard.Parent != contentPanel)
                dashboard.Parent.Controls.Remove(dashboard);

            dashboard.SuspendLayout();
            dashboard.Dock = DockStyle.None;
            dashboard.MinimumSize = Size.Empty;
            dashboard.MaximumSize = Size.Empty;
            dashboard.Bounds = contentPanel.ClientRectangle;

            if (dashboard.Parent != contentPanel)
                contentPanel.Controls.Add(dashboard);

            dashboard.ResumeLayout(true);
            dashboard.Show();
            dashboard.BringToFront();
            AturDashboard();
        }

        // Dashboard selalu mengisi area konten (di dalam padding)
        private void AturDashboard()
        {
            if (dashboard != null && !dashboard.IsDisposed && dashboard.Parent == contentPanel)
                dashboard.Bounds = contentPanel.ClientRectangle;
        }

        // Menampilkan UserControl halaman penuh (mengatur margin-nya sendiri)
        private void TampilkanHalaman(string judul, MenuButton menu, Control halaman)
        {
            BersihkanKonten();
            lblJudul.Text = judul;
            SetAktif(menu);
            contentPanel.Padding = Padding.Empty;

            halaman.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(halaman);
            halaman.BringToFront();
        }

        private void TampilkanData()
        {
            if (!Auth.Bisa(peran, Izin.KelolaData))
            {
                Notif.Tampil(this, "Akses Ditolak",
                    "Hanya Administrator yang dapat mengelola data tempat sampah.", NotifType.Error);
                return;
            }

            if (!DataAktif)
            {
                TampilkanInfo("Data Tempat Sampah",
                    "Menu ini disiapkan untuk pengembangan CRUD pada pertemuan berikutnya.",
                    "\uE74D", btnData);
                return;
            }

            TampilkanHalaman("Data Tempat Sampah", btnData, new PageData(namaUser, peran));
        }

        private void TampilkanLaporan()
        {
            if (!Auth.Bisa(peran, Izin.LihatLaporan))
            {
                Notif.Tampil(this, "Akses Ditolak",
                    "Anda tidak memiliki akses ke halaman laporan.", NotifType.Error);
                return;
            }

            if (!LaporanAktif)
            {
                TampilkanInfo("Laporan",
                    "Menu laporan akan dikembangkan pada tahap Reports.",
                    "\uE8A5", btnLaporan);
                return;
            }

            TampilkanHalaman("Laporan", btnLaporan, new PageLaporan());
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
            if (jam != null) { jam.Stop(); jam.Dispose(); jam = null; }

            if (dashboard != null)
            {
                dashboard.Dispose();
                dashboard = null;
            }

            base.OnFormClosed(e);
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