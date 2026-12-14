using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public static class UI
    {
        public const string IconFont = "Segoe MDL2 Assets";
        private const uint SpiGetClientAreaAnimation = 0x1042;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint parameter, ref bool value, uint update);

        public static bool ReducedMotion
        {
            get
            {
                bool enabled = true;
                return !SystemParametersInfo(SpiGetClientAreaAnimation, 0, ref enabled, 0) || !enabled;
            }
        }

        public static void TampilkanToast(Control owner, string pesan)
        {
            Form pemilik = owner as Form ?? (owner != null ? owner.FindForm() : null);
            if (pemilik == null || pemilik.IsDisposed || string.IsNullOrWhiteSpace(pesan)) return;
            new ToastForm(pemilik, pesan).Tampilkan();
        }

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            int d = Math.Max(1, radius * 2);
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Membuat control (tombol / label) berujung membulat. Panggil SEKALI per control.
        public static void Bulatkan(Control c, int radius, Color? border = null)
        {
            Action apply = delegate
            {
                if (c.Width < 2 || c.Height < 2) return;
                using (GraphicsPath p = RoundRect(new Rectangle(0, 0, c.Width, c.Height), radius))
                    c.Region = new Region(p);
            };
            apply();
            c.SizeChanged += delegate { apply(); };

            if (border.HasValue)
            {
                c.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath p = RoundRect(
                        new Rectangle(1, 1, c.Width - 3, c.Height - 3), radius))
                    using (Pen pen = new Pen(border.Value, 2))
                        e.Graphics.DrawPath(pen, p);
                };
            }
        }

        // Membuat control berbentuk lingkaran (untuk ikon).
        public static void Lingkaran(Control c)
        {
            Action apply = delegate
            {
                if (c.Width < 2 || c.Height < 2) return;
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddEllipse(0, 0, c.Width, c.Height);
                    c.Region = new Region(p);
                }
            };
            apply();
            c.SizeChanged += delegate { apply(); };
        }

        // Warna pucat dari sebuah warna (untuk latar ikon).
        public static Color Tint(Color c, int persen = 85)
        {
            return Color.FromArgb(
                c.R + (255 - c.R) * persen / 100,
                c.G + (255 - c.G) * persen / 100,
                c.B + (255 - c.B) * persen / 100);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        // Placeholder untuk TextBox (.NET Framework & .NET modern)
        public static void SetPlaceholder(TextBox tb, string text)
        {
            EventHandler apply = (s, e) => SendMessage(tb.Handle, 0x1501, (IntPtr)1, text);
            tb.HandleCreated += apply;
            if (tb.IsHandleCreated) apply(tb, EventArgs.Empty);
        }
    }

    internal sealed class ToastForm : Form
    {
        private readonly Form pemilik;
        private readonly Timer timer;
        private readonly bool tanpaAnimasi;
        private int frame;
        private Point lokasiAkhir;

        public ToastForm(Form pemilik, string pesan)
        {
            this.pemilik = pemilik;
            tanpaAnimasi = UI.ReducedMotion;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(20, 91, 59);
            ForeColor = Color.White;
            Size = new Size(310, 64);
            Opacity = tanpaAnimasi ? 1 : 0;
            Padding = new Padding(18, 8, 18, 8);
            Controls.Add(new Label
            {
                Text = pesan,
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            });
            timer = new Timer { Interval = tanpaAnimasi ? 2700 : 16 };
            timer.Tick += Timer_Tick;
            FormClosed += (s, e) => timer.Dispose();
        }

        public void Tampilkan()
        {
            lokasiAkhir = new Point(pemilik.Right - Width - 24, pemilik.Bottom - Height - 24);
            Location = tanpaAnimasi ? lokasiAkhir : new Point(lokasiAkhir.X + 24, lokasiAkhir.Y);
            Show(pemilik);
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            frame += tanpaAnimasi ? 2700 : 16;
            if (!tanpaAnimasi && frame <= 240)
            {
                double t = Math.Min(1, frame / 240.0);
                double eased = 1 - Math.Pow(1 - t, 3);
                Location = new Point(lokasiAkhir.X + 24 - (int)(24 * eased), lokasiAkhir.Y);
                Opacity = eased;
                return;
            }
            if (frame < 2900) return;
            if (tanpaAnimasi || frame >= 3150)
            {
                timer.Stop();
                Close();
                return;
            }
            Opacity = Math.Max(0, 1 - (frame - 2900) / 250.0);
        }
    }

    // Panel kartu dengan sudut membulat, garis tepi, dan aksen warna di kiri.
    public class RoundedPanel : Panel
    {
        private Color fill = Color.White;
        private bool hover;

        public int Radius { get; set; } = 14;
        public Color Border { get; set; } = Color.FromArgb(220, 230, 224);
        public Color Accent { get; set; } = Color.Empty;

        public Color Fill
        {
            get { return fill; }
            set { fill = value; BackColor = value; Invalidate(); }
        }

        public RoundedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Cursor = Cursors.Default;
            MouseEnter += (s, e) => { hover = true; Invalidate(); };
            MouseLeave += (s, e) =>
            {
                hover = ClientRectangle.Contains(PointToClient(Cursor.Position));
                Invalidate();
            };
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (GraphicsPath p = UI.RoundRect(
                new Rectangle(0, 0, Width - 1, Height - 1), Radius))
            {
                if (fill == Color.White)
                {
                    using (GraphicsPath shadow = UI.RoundRect(
                        new Rectangle(2, 3, Width - 5, Height - 5), Radius))
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(14, 20, 91, 59)))
                        g.FillPath(shadowBrush, shadow);
                }

                using (SolidBrush br = new SolidBrush(hover && fill == Color.White
                    ? Color.FromArgb(252, 255, 253) : fill))
                    g.FillPath(br, p);

                if (Accent != Color.Empty)
                {
                    g.SetClip(p);
                    using (SolidBrush ab = new SolidBrush(Accent))
                        g.FillRectangle(ab, 0, 0, 5, Height);
                    g.ResetClip();
                }

                using (Pen pen = new Pen(hover ? UI.Tint(Border, 48) : Border, hover ? 1.8f : 1.2f))
                    g.DrawPath(pen, p);
            }

            base.OnPaint(e);
        }
    }
}