using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace SmartTrashBinApp
{
    // Panel tanpa flicker (DoubleBuffered)
    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public partial class LoginForm : Form
    {
        public string Username { get; private set; }
        public UserRole Peran { get; private set; }

        private int failedAttempts = 0;
        private const int maxAttempts = 3;
        private bool sedangLogin = false;

        private readonly Color hijauTua = Color.FromArgb(13, 79, 49);
        private readonly Color hijau = Color.FromArgb(13, 130, 76);
        private readonly Color hijauTerang = Color.FromArgb(46, 204, 113);
        private readonly Color teksGelap = Color.FromArgb(35, 55, 48);
        private readonly Color borderInput = Color.FromArgb(200, 210, 222);

        private const string IconFont = "Segoe MDL2 Assets"; // ada di Windows 10/11

        private BufferedPanel pnlBrand;
        private BufferedPanel pnlLogin;
        private readonly Timer timerIlustrasi = new Timer { Interval = 40 };
        private float faseIlustrasi;
        private Label lblPasswordEye;

        public LoginForm()
        {
            InitializeComponent();
            BangunTampilanLogin();
            if (!UI.ReducedMotion)
            {
                timerIlustrasi.Tick += (s, e) =>
                {
                    faseIlustrasi += 0.045f;
                    if (faseIlustrasi >= (float)(Math.PI * 2)) faseIlustrasi -= (float)(Math.PI * 2);
                    if (pnlBrand != null && !pnlBrand.IsDisposed) pnlBrand.Invalidate();
                };
                timerIlustrasi.Start();
            }
            FormClosed += (s, e) => timerIlustrasi.Dispose();
        }

        // ===================================================
        //  BANGUN TAMPILAN
        // ===================================================
        private void BangunTampilanLogin()
        {
            SuspendLayout();

            Text = "Login - Smart Trash Bin Monitoring";
            AppBrand.TerapkanIkonForm(this); // Ikon pojok kiri atas jendela Login seragam
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(1050, 650);

            Controls.Clear(); // buang layout lama, kontrol lama dipakai ulang
            if (pnlHeader != null && !pnlHeader.IsDisposed) pnlHeader.Dispose();

            // ---------- PANEL KIRI ----------
            pnlBrand = new BufferedPanel
            {
                Dock = DockStyle.Left,
                Width = 390,
                BackColor = hijauTua
            };
            pnlBrand.Paint += PnlBrand_Paint;

            PictureBox logoLogin = new PictureBox
            {
                Image = AppBrand.GambarLogo(84, denganBackgroundKotak: false),
                SizeMode = PictureBoxSizeMode.CenterImage,
                BackColor = Color.Transparent,
                Bounds = new Rectangle(115, 40, 160, 100)
            };
            pnlBrand.Controls.Add(logoLogin);

            AddBrandLabel("SMART TRASH BIN", "Segoe UI", 22F, FontStyle.Bold,
                Color.White, new Rectangle(15, 150, 360, 45));
            AddBrandLabel("MONITORING SYSTEM", "Segoe UI", 13F, FontStyle.Regular,
                Color.FromArgb(220, 245, 230), new Rectangle(15, 200, 360, 35));

            Panel garis = new Panel
            {
                BackColor = hijauTerang,
                Size = new Size(120, 4),
                Location = new Point(135, 250)
            };
            pnlBrand.Controls.Add(garis);

            AddBrandLabel(
                "Sistem monitoring tempat sampah\nberbasis Internet of Things (IoT)\n" +
                "untuk lingkungan yang lebih bersih\ndan sehat.",
                "Segoe UI", 10.5F, FontStyle.Regular,
                Color.WhiteSmoke, new Rectangle(20, 266, 350, 88));

            AddBrandLabel(
                "\"Buang Sampah pada Tempatnya,\nBiar Sistem yang Pantau Sisanya.\"",
                "Segoe UI", 9.5F, FontStyle.Italic,
                Color.FromArgb(190, 240, 210), new Rectangle(20, 358, 350, 42));

            AddBrandLabel("SMART  •  GREEN  •  CONNECTED", "Segoe UI", 9F, FontStyle.Bold,
                hijau, new Rectangle(0, 610, 390, 30));

            Controls.Add(pnlBrand);

            // ---------- PANEL KANAN ----------
            pnlLogin = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            Controls.Add(pnlLogin);
            pnlLogin.BringToFront();

            const int x = 85;

            AddLabel(pnlLogin, "Selamat Datang!", "Segoe UI", 26F, FontStyle.Bold,
                hijauTua, new Rectangle(x, 45, 490, 55));
            AddLabel(pnlLogin,
                "Silakan login untuk masuk ke dashboard\nSmart Trash Bin Monitoring.",
                "Segoe UI", 11F, FontStyle.Regular,
                Color.DimGray, new Rectangle(x, 105, 490, 55));

            // --- Username ---
            AddLabel(pnlLogin, "\uE77B", IconFont, 14F, FontStyle.Regular,
                hijau, new Rectangle(x, 183, 28, 28));
            StyleLabel(label1, "Username", 11F, FontStyle.Bold, teksGelap,
                new Rectangle(x + 30, 183, 300, 28));
            pnlLogin.Controls.Add(label1);

            BuatInput(txtUsername, "\uE77B", "Masukkan username", x, 218, false);

            // --- Password ---
            AddLabel(pnlLogin, "\uE72E", IconFont, 14F, FontStyle.Regular,
                hijau, new Rectangle(x, 283, 28, 28));
            StyleLabel(label2, "Password", 11F, FontStyle.Bold, teksGelap,
                new Rectangle(x + 30, 283, 300, 28));
            pnlLogin.Controls.Add(label2);

            BuatInput(txtPassword, "\uE72E", "Masukkan password", x, 318, true);

            // --- Checkbox ---
            chkShowPass.Text = "Tampilkan Password";
            chkShowPass.Font = new Font("Segoe UI", 10.5F);
            chkShowPass.ForeColor = teksGelap;
            chkShowPass.BackColor = Color.White;
            chkShowPass.AutoSize = false;
            chkShowPass.Bounds = new Rectangle(x, 382, 240, 28);
            chkShowPass.TabIndex = 2;
            pnlLogin.Controls.Add(chkShowPass);

            // --- Pesan error ---
            lblMessage.Text = "";
            lblMessage.AutoSize = false;
            lblMessage.Font = new Font("Segoe UI", 9.5F);
            lblMessage.ForeColor = Color.FromArgb(220, 30, 30);
            lblMessage.BackColor = Color.White;
            lblMessage.Bounds = new Rectangle(x, 414, 490, 28);
            lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            pnlLogin.Controls.Add(lblMessage);

            // --- Tombol ---
            btnLogin.Text = "LOGIN";
            btnLogin.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnLogin.BackColor = hijau;
            btnLogin.ForeColor = Color.White;
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Cursor = Cursors.Hand;
            btnLogin.Bounds = new Rectangle(x, 452, 235, 52);
            btnLogin.TabIndex = 3;
            btnLogin.Enabled = true;
            btnLogin.Visible = true;
            btnLogin.UseVisualStyleBackColor = false;
            Bulatkan(btnLogin, 10, null);
            pnlLogin.Controls.Add(btnLogin);

            btnCancel.Text = "BATAL";
            btnCancel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnCancel.BackColor = Color.White;
            btnCancel.ForeColor = hijau;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Cursor = Cursors.Hand;
            btnCancel.Bounds = new Rectangle(x + 255, 452, 235, 52);
            btnCancel.TabIndex = 4;
            btnCancel.Enabled = true;
            btnCancel.Visible = true;
            btnCancel.UseVisualStyleBackColor = false;
            Bulatkan(btnCancel, 10, hijau);
            pnlLogin.Controls.Add(btnCancel);

            // --- Footer ---
            Panel footerLine = new Panel
            {
                BackColor = Color.FromArgb(225, 232, 227),
                Bounds = new Rectangle(x, 540, 490, 1)
            };
            pnlLogin.Controls.Add(footerLine);

            AddLabel(pnlLogin, "\uEA18", IconFont, 20F, FontStyle.Regular,
                hijau, new Rectangle(x, 555, 32, 36));
            AddLabel(pnlLogin, "Smart Trash Bin Monitoring System\nVersion 1.0",
                "Segoe UI", 9.5F, FontStyle.Regular,
                Color.DimGray, new Rectangle(x + 42, 553, 448, 42));

            AcceptButton = btnLogin;
            CancelButton = btnCancel;
            ActiveControl = txtUsername;

            ResumeLayout(false);
        }

        // ===================================================
        //  HELPER UI
        // ===================================================
        private void AddBrandLabel(string text, string font, float size, FontStyle style,
            Color color, Rectangle r)
        {
            AddLabel(pnlBrand, text, font, size, style, color, r, ContentAlignment.MiddleCenter);
        }

        private void AddLabel(Control parent, string text, string font, float size,
            FontStyle style, Color color, Rectangle r,
            ContentAlignment align = ContentAlignment.TopLeft)
        {
            Label l = new Label
            {
                Text = text,
                Font = new Font(font, size, style),
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = r,
                TextAlign = align
            };
            parent.Controls.Add(l);
        }

        private void StyleLabel(Label l, string text, float size, FontStyle style,
            Color color, Rectangle r)
        {
            l.Text = text;
            l.Font = new Font("Segoe UI", size, style);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = false;
            l.Bounds = r;
            l.TextAlign = ContentAlignment.MiddleLeft;
        }

        // Kotak input membulat: [ikon | garis | textbox (+ mata)]
        private void BuatInput(TextBox tb, string icon, string placeholder, int x, int y, bool isPassword)
        {
            BufferedPanel box = new BufferedPanel
            {
                Bounds = new Rectangle(x, y, 490, 52),
                BackColor = Color.White,
                Cursor = Cursors.IBeam
            };
            box.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = RoundRect(new Rectangle(0, 0, box.Width - 1, box.Height - 1), 10))
                {
                    if (tb.Focused)
                    {
                        using (Pen glow = new Pen(Color.FromArgb(34, hijau), 7F))
                            e.Graphics.DrawPath(glow, p);
                    }
                    using (Pen pen = new Pen(tb.Focused ? hijau : borderInput, tb.Focused ? 2.2F : 1.5F))
                        e.Graphics.DrawPath(pen, p);
                }
                using (Pen sep = new Pen(tb.Focused ? Color.FromArgb(150, hijau) : borderInput))
                    e.Graphics.DrawLine(sep, 58, 1, 58, box.Height - 2);
            };
            box.Click += (s, e) => tb.Focus();

            Label ico = new Label
            {
                Text = icon,
                Font = new Font(IconFont, 18F),
                ForeColor = hijau,
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(0, 0, 58, 52),
                TextAlign = ContentAlignment.MiddleCenter
            };
            ico.Click += (s, e) => tb.Focus();
            box.Controls.Add(ico);

            tb.BorderStyle = BorderStyle.None;
            tb.Font = new Font("Segoe UI", 12F);
            tb.BackColor = Color.White;
            tb.ForeColor = teksGelap;
            tb.Width = isPassword ? 490 - 58 - 14 - 50 : 490 - 58 - 24;
            tb.Location = new Point(72, (52 - tb.Height) / 2);
            tb.MaxLength = isPassword ? 100 : 50;
            SetPlaceholder(tb, placeholder);
            tb.GotFocus += (s, e) => box.Invalidate();
            tb.LostFocus += (s, e) => box.Invalidate();
            tb.TabIndex = isPassword ? 1 : 0;
            box.Controls.Add(tb);

            if (isPassword)
            {
                tb.UseSystemPasswordChar = true;
                lblPasswordEye = new Label
                {
                    Text = "\uE7B3",
                    Font = new Font(IconFont, 16F),
                    ForeColor = Color.Gray,
                    BackColor = Color.Transparent,
                    AutoSize = false,
                    Bounds = new Rectangle(490 - 50, 0, 46, 52),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };
                lblPasswordEye.Click += (s, e) => chkShowPass.Checked = !chkShowPass.Checked;
                box.Controls.Add(lblPasswordEye);
            }

            pnlLogin.Controls.Add(box);
        }

        private static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void Bulatkan(Button b, int radius, Color? border)
        {
            Action apply = () =>
            {
                using (GraphicsPath p = RoundRect(new Rectangle(0, 0, b.Width, b.Height), radius))
                    b.Region = new Region(p);
            };
            apply();
            b.SizeChanged += (s, e) => apply();

            if (border.HasValue)
            {
                b.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath p = RoundRect(
                        new Rectangle(1, 1, b.Width - 3, b.Height - 3), radius))
                    using (Pen pen = new Pen(border.Value, 2))
                        e.Graphics.DrawPath(pen, p);
                };
            }
        }

        // ===================================================
        //  ILUSTRASI PANEL KIRI (digambar lewat kode)
        // ===================================================
        private void PnlBrand_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Gelombang bawah
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(18, 100, 62)))
                g.FillEllipse(b1, -150, 540, 700, 300);
            using (SolidBrush b2 = new SolidBrush(hijauTerang))
                g.FillEllipse(b2, -100, 596, 620, 300);
            g.FillEllipse(Brushes.White, -80, 608, 600, 300);

            // Bayangan tanah
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(70, 46, 204, 113)))
                g.FillEllipse(sh, 105, 565, 180, 34);

            // Daun
            using (SolidBrush l1 = new SolidBrush(Color.FromArgb(30, 140, 80)))
            using (SolidBrush l2 = new SolidBrush(Color.FromArgb(46, 175, 100)))
            {
                DrawLeaf(g, l1, new PointF(150, 585), new PointF(88, 490), 34);
                DrawLeaf(g, l2, new PointF(135, 585), new PointF(70, 545), 22);
                DrawLeaf(g, l1, new PointF(240, 585), new PointF(305, 485), 34);
                DrawLeaf(g, l2, new PointF(252, 585), new PointF(322, 540), 22);
            }

            // Sinyal WiFi
            int alphaWifi = UI.ReducedMotion ? 255 : 155 + (int)(75 * (0.5 + 0.5 * Math.Sin(faseIlustrasi * 1.5)));
            Color warnaWifi = Color.FromArgb(Math.Max(0, Math.Min(255, alphaWifi)), hijauTerang);
            using (Pen wp = new Pen(warnaWifi, 4))
            {
                wp.StartCap = LineCap.Round;
                wp.EndCap = LineCap.Round;
                float cx = 195, cy = 436;
                foreach (float r in new float[] { 10, 20, 30 })
                    g.DrawArc(wp, cx - r, cy - r, r * 2, r * 2, 225, 90);
                using (SolidBrush dotBrush = new SolidBrush(warnaWifi))
                    g.FillEllipse(dotBrush, cx - 3, cy - 3, 7, 7);
            }

            // Badan tong
            Color tong = Color.FromArgb(40, 175, 95);
            Color tongGelap = Color.FromArgb(25, 140, 75);
            GraphicsState stateTong = g.Save();
            if (!UI.ReducedMotion)
                g.TranslateTransform(0, (float)(Math.Sin(faseIlustrasi) * 3.5));
            using (SolidBrush body = new SolidBrush(tong))
            using (SolidBrush lid = new SolidBrush(Color.FromArgb(60, 195, 110)))
            using (SolidBrush dark = new SolidBrush(tongGelap))
            {
                PointF[] badan =
                {
                    new PointF(138, 475), new PointF(252, 475),
                    new PointF(240, 585), new PointF(150, 585)
                };
                g.FillPolygon(body, badan);

                using (GraphicsPath tutup = RoundRect(new Rectangle(125, 450, 140, 28), 8))
                    g.FillPath(lid, tutup);
                using (GraphicsPath slot = RoundRect(new Rectangle(145, 456, 100, 8), 4))
                    g.FillPath(dark, slot);

                // Sensor kecil
                using (GraphicsPath sensor = RoundRect(new Rectangle(180, 490, 30, 10), 5))
                    g.FillPath(Brushes.Black, sensor);
            }

            // Simbol daur ulang di tong
            using (Font f = new Font("Segoe UI Symbol", 40F))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
            {
                g.DrawString("♻", f, Brushes.White, new RectangleF(145, 505, 100, 70), sf);
            }
            g.Restore(stateTong);
        }

        private void DrawLeaf(Graphics g, Brush brush, PointF b, PointF t, float width)
        {
            float mx = (b.X + t.X) / 2, my = (b.Y + t.Y) / 2;
            float dx = t.X - b.X, dy = t.Y - b.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len * width, ny = dx / len * width;

            using (GraphicsPath p = new GraphicsPath())
            {
                PointF c1 = new PointF(mx + nx, my + ny);
                PointF c2 = new PointF(mx - nx, my - ny);
                p.AddBezier(b, c1, c1, t);
                p.AddBezier(t, c2, c2, b);
                g.FillPath(brush, p);
            }
        }

        // ===================================================
        //  EVENT (dipakai oleh Designer.cs)
        // ===================================================
        private void LoginForm_Load(object sender, EventArgs e)
        {
            lblMessage.Text = "";
            txtUsername.Focus();
        }

        private void btnLogin_Click_1(object sender, EventArgs e)
        {
            ProsesLogin();
        }

        private void chkShowPass_CheckedChanged_1(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPass.Checked;
            if (lblPasswordEye != null)
            {
                lblPasswordEye.Text = chkShowPass.Checked ? "\uE7B4" : "\uE7B3";
                lblPasswordEye.ForeColor = chkShowPass.Checked ? hijau : Color.Gray;
            }
        }

        private void btnCancel_Click_1(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void TampilPesan(string pesan)
        {
            lblMessage.Text = "⚠  " + pesan;
        }

        private void ProsesLogin()
        {
            if (sedangLogin) return;

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                TampilPesan("Username dan password wajib diisi!");
                if (string.IsNullOrWhiteSpace(username)) txtUsername.Focus();
                else txtPassword.Focus();
                return;
            }

            sedangLogin = true;
            btnLogin.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                UserRole peran;
                string errorDatabase;
                bool loginValid = Auth.Login(username, password, out peran, out errorDatabase);

                if (!string.IsNullOrEmpty(errorDatabase))
                {
                    TampilPesan("Koneksi database bermasalah. Periksa SQL Server Anda.");
                    Notif.Tampil(this, "Error Database",
                        "Terjadi kesalahan koneksi database:\n" + errorDatabase,
                        NotifType.Error);
                    return;
                }

                if (loginValid)
                {
                    Username = username;
                    Peran = peran;
                    Notif.Tampil(this, "Login Berhasil",
                        $"Selamat datang, {username}!\nAnda masuk sebagai {Auth.NamaPeran(peran)}.",
                        NotifType.Sukses);
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }

                failedAttempts++;
                int sisa = maxAttempts - failedAttempts;

                if (failedAttempts >= maxAttempts)
                {
                    Notif.Tampil(this, "Akses Ditolak",
                        "Anda sudah 3 kali salah memasukkan password. Aplikasi akan ditutup.",
                        NotifType.Error);
                    DialogResult = DialogResult.Abort;
                    Close();
                }
                else
                {
                    TampilPesan($"Username atau password salah! Sisa percobaan: {sisa}");
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
            finally
            {
                sedangLogin = false;
                if (!IsDisposed)
                {
                    btnLogin.Enabled = true;
                    Cursor = Cursors.Default;
                }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int EM_SETCUEBANNER = 0x1501;

        private void SetPlaceholder(TextBox tb, string text)
        {
            EventHandler apply = (s, e) =>
                SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text);

            tb.HandleCreated += apply;
            if (tb.IsHandleCreated) apply(tb, EventArgs.Empty);
        }
    }
}