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

    // Panel kartu dengan sudut membulat, garis tepi, dan aksen warna di kiri.
    public class RoundedPanel : Panel
    {
        private Color fill = Color.White;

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
                using (SolidBrush br = new SolidBrush(fill))
                    g.FillPath(br, p);

                if (Accent != Color.Empty)
                {
                    g.SetClip(p);
                    using (SolidBrush ab = new SolidBrush(Accent))
                        g.FillRectangle(ab, 0, 0, 5, Height);
                    g.ResetClip();
                }

                using (Pen pen = new Pen(Border, 1.5f))
                    g.DrawPath(pen, p);
            }

            base.OnPaint(e);
        }
    }
}