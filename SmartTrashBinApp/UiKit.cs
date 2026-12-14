using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    // Warna tema yang dipakai bersama
    public static class Tema
    {
        public static readonly Color Hijau = Color.FromArgb(20, 91, 59);
        public static readonly Color HijauMuda = Color.FromArgb(235, 245, 237);
        public static readonly Color HijauStatus = Color.FromArgb(35, 139, 91);
        public static readonly Color Oranye = Color.FromArgb(225, 139, 32);
        public static readonly Color Merah = Color.FromArgb(199, 59, 59);
        public static readonly Color Biru = Color.FromArgb(48, 99, 175);
        public static readonly Color Abu = Color.FromArgb(130, 140, 135);
        public static readonly Color TeksGelap = Color.FromArgb(35, 55, 48);
        public static readonly Color TeksRedup = Color.FromArgb(112, 126, 118);
        public static readonly Color Garis = Color.FromArgb(220, 230, 224);

        public static Color WarnaStatus(string status)
        {
            if (status == "PENUH") return Merah;
            if (status == "HAMPIR PENUH") return Oranye;
            return HijauStatus;
        }
    }

    // Label status berbentuk pil: ● TEKS
    public static class Pil
    {
        public static void Gambar(Graphics g, Rectangle sel, string teks, Color warna, int padKiri = 12)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Font f = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            {
                SizeF ts = g.MeasureString(teks, f);
                int tinggi = 26;
                int lebar = (int)ts.Width + 38;
                Rectangle r = new Rectangle(sel.X + padKiri, sel.Y + (sel.Height - tinggi) / 2, lebar, tinggi);

                using (GraphicsPath p = UI.RoundRect(r, tinggi / 2))
                using (SolidBrush bg = new SolidBrush(UI.Tint(warna, 88)))
                    g.FillPath(bg, p);

                using (SolidBrush dot = new SolidBrush(warna))
                    g.FillEllipse(dot, r.X + 12, r.Y + tinggi / 2 - 3, 7, 7);

                using (SolidBrush tx = new SolidBrush(warna))
                    g.DrawString(teks, f, tx, r.X + 24, r.Y + (tinggi - ts.Height) / 2);
            }
        }
    }

    // Gaya tabel modern: header terang, baris lega, pemisah tipis
    public static class TabelGaya
    {
        public static void Terapkan(DataGridView dgv)
        {
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.AllowUserToOrderColumns = false;
            dgv.ReadOnly = true;
            dgv.MultiSelect = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.EnableHeadersVisualStyles = false;
            dgv.GridColor = Color.FromArgb(236, 241, 238);

            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 40;

            Color headerBg = Color.FromArgb(246, 249, 247);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = headerBg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Tema.TeksRedup;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(12, 0, 0, 0);

            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgv.DefaultCellStyle.ForeColor = Tema.TeksGelap;
            dgv.DefaultCellStyle.BackColor = Color.White;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 244, 237);
            dgv.DefaultCellStyle.SelectionForeColor = Tema.TeksGelap;
            dgv.DefaultCellStyle.Padding = new Padding(12, 0, 0, 0);
            dgv.RowTemplate.Height = 44;
            dgv.CellMouseEnter += (s, e) =>
            {
                if (e.RowIndex >= 0 && !dgv.Rows[e.RowIndex].Selected)
                    dgv.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(245, 250, 247);
            };
            dgv.CellMouseLeave += (s, e) =>
            {
                if (e.RowIndex >= 0 && !dgv.Rows[e.RowIndex].Selected)
                    dgv.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.White;
            };
        }
    }

    // Kartu statistik: judul, angka besar, keterangan, ikon bulat di kanan atas
    public class StatCard : Control
    {
        public string Judul { get; set; } = "";
        public string Nilai { get; set; } = "";
        public string Keterangan { get; set; } = "";
        public string Ikon { get; set; } = "\uE946";
        public Color Warna { get; set; } = Tema.Hijau;
        public bool Sorot { get; set; }   // true = kartu hijau penuh
        private bool hover;

        public StatCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 92;
            MouseEnter += (s, e) => { hover = true; Invalidate(); };
            MouseLeave += (s, e) => { hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = UI.RoundRect(r, 16))
            {
                if (!Sorot)
                {
                    using (GraphicsPath shadow = UI.RoundRect(new Rectangle(2, 3, Width - 5, Height - 5), 16))
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(hover ? 24 : 14, 20, 91, 59)))
                        g.FillPath(shadowBrush, shadow);
                }
                using (SolidBrush b = new SolidBrush(Sorot ? Warna : (hover ? Color.FromArgb(252, 255, 253) : Color.White)))
                    g.FillPath(b, p);
                if (!Sorot)
                    using (Pen pen = new Pen(hover ? UI.Tint(Tema.Garis, 48) : Tema.Garis, hover ? 1.8f : 1.5f))
                        g.DrawPath(pen, p);
            }

            Color cRedup = Sorot ? Color.FromArgb(215, 240, 224) : Tema.TeksRedup;
            Color cNilai = Sorot ? Color.White : Tema.TeksGelap;

            using (Font fj = new Font("Segoe UI", 9.5F))
            using (SolidBrush bj = new SolidBrush(cRedup))
                g.DrawString(Judul, fj, bj, 20, 12);

            // Angka mengecil otomatis bila terlalu panjang
            float ukuran = 20F;
            using (Font uji = new Font("Segoe UI", 20F, FontStyle.Bold))
                if (g.MeasureString(Nilai, uji).Width > Width - 36 - 44) ukuran = 15F;

            using (Font fn = new Font("Consolas", ukuran, FontStyle.Bold))
            using (SolidBrush bn = new SolidBrush(cNilai))
                g.DrawString(Nilai, fn, bn, 18, ukuran > 16 ? 28 : 33);

            using (Font fk = new Font("Segoe UI", 8.5F))
            using (SolidBrush bk = new SolidBrush(cRedup))
                g.DrawString(Keterangan, fk, bk, 20, Height - 26);

            RectangleF ic = new RectangleF(Width - 20 - 34, 14, 34, 34);
            using (SolidBrush bi = new SolidBrush(Sorot ? Color.White : UI.Tint(Warna)))
                g.FillEllipse(bi, ic);
            using (Font fi = new Font(UI.IconFont, 13F))
            using (SolidBrush bg2 = new SolidBrush(Warna))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                g.DrawString(Ikon, fi, bg2, ic, sf);
        }
    }

    // Diagram donut dengan legenda di kanan
    public class DonutChart : Control
    {
        public class Irisan
        {
            public string Nama;
            public double Nilai;
            public Color Warna;
        }

        public List<Irisan> Data = new List<Irisan>();
        public string TeksTengah = "";
        public string SubTengah = "";

        public DonutChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);

            int sisi = Math.Min(Height - 10, (int)(Width * 0.44));
            if (sisi < 60) sisi = Math.Max(40, Math.Min(Width, Height) - 8);
            Rectangle ring = new Rectangle(4, (Height - sisi) / 2, sisi, sisi);
            int tebal = Math.Max(14, (int)(sisi * 0.17f));
            Rectangle busur = Rectangle.Inflate(ring, -tebal / 2, -tebal / 2);

            double total = 0;
            int terisi = 0;
            foreach (Irisan i in Data) { total += i.Nilai; if (i.Nilai > 0) terisi++; }

            using (Pen track = new Pen(Color.FromArgb(232, 238, 234), tebal))
                g.DrawEllipse(track, busur);

            if (total > 0)
            {
                float mulai = -90f;
                float celah = terisi > 1 ? 3f : 0f;
                foreach (Irisan i in Data)
                {
                    if (i.Nilai <= 0) continue;
                    float sapuan = (float)(i.Nilai / total * 360.0);
                    using (Pen pen = new Pen(i.Warna, tebal))
                        g.DrawArc(pen, busur, mulai, Math.Max(0.5f, sapuan - celah));
                    mulai += sapuan;
                }
            }

            // Teks di tengah
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
            {
                RectangleF tengah = new RectangleF(ring.X, ring.Y, ring.Width, ring.Height);
                using (Font f1 = new Font("Segoe UI", 16F, FontStyle.Bold))
                using (SolidBrush b1 = new SolidBrush(Tema.TeksGelap))
                    g.DrawString(TeksTengah, f1, b1,
                        new RectangleF(tengah.X, tengah.Y + tengah.Height / 2 - 24, tengah.Width, 28), sf);
                using (Font f2 = new Font("Segoe UI", 8.5F))
                using (SolidBrush b2 = new SolidBrush(Tema.TeksRedup))
                    g.DrawString(SubTengah, f2, b2,
                        new RectangleF(tengah.X, tengah.Y + tengah.Height / 2 + 2, tengah.Width, 20), sf);
            }

            // Legenda
            int xLegenda = ring.Right + 14;
            if (Width - xLegenda > 155)
            {
                int tinggiBaris = 26;
                int y0 = (Height - Data.Count * tinggiBaris) / 2;
                using (Font fl = new Font("Segoe UI", 9.5F))
                using (Font fv = new Font("Segoe UI", 9.5F, FontStyle.Bold))
                using (SolidBrush bt = new SolidBrush(Tema.TeksGelap))
                using (StringFormat kanan = new StringFormat { Alignment = StringAlignment.Far })
                {
                    for (int k = 0; k < Data.Count; k++)
                    {
                        int y = y0 + k * tinggiBaris;
                        using (SolidBrush dot = new SolidBrush(Data[k].Warna))
                            g.FillEllipse(dot, xLegenda, y + 6, 10, 10);
                        g.DrawString(Data[k].Nama, fl, bt, xLegenda + 18, y + 2);

                        string persen = total > 0
                            ? Data[k].Nilai.ToString("0") + "  (" + (Data[k].Nilai / total * 100).ToString("0") + "%)"
                            : "0";
                        g.DrawString(persen, fv, bt,
                            new RectangleF(xLegenda, y + 2, Width - xLegenda - 6, 20), kanan);
                    }
                }
            }
        }
    }

    // Grafik garis halus dengan area gradien
    public class LineChart : Control
    {
        public List<double> Nilai = new List<double>();
        public List<string> Label = new List<string>();
        public Color Warna = Tema.HijauStatus;
        public double Maks = 100;
        private readonly Timer timerGaris;
        private readonly ToolTip tooltip = new ToolTip();
        private float kemajuanGaris = 1f;

        public LineChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            timerGaris = new Timer { Interval = 16 };
            timerGaris.Tick += (s, e) =>
            {
                kemajuanGaris = Math.Min(1f, kemajuanGaris + 0.045f);
                Invalidate();
                if (kemajuanGaris >= 1f) timerGaris.Stop();
            };
        }

        public void MulaiAnimasi()
        {
            kemajuanGaris = UI.ReducedMotion ? 1f : 0f;
            if (kemajuanGaris < 1f) timerGaris.Start();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int titik = -1;
            double jarak = 12 * 12;
            RectangleF plot = new RectangleF(42, 10, Width - 58, Height - 38);
            if (plot.Width <= 0 || plot.Height <= 0 || Nilai.Count == 0) return;
            for (int i = 0; i < Nilai.Count; i++)
            {
                float x = Nilai.Count == 1 ? plot.Left + plot.Width / 2 : plot.Left + plot.Width * i / (Nilai.Count - 1f);
                float y = plot.Bottom - (float)(Math.Max(0, Math.Min(Maks, Nilai[i])) / Maks) * plot.Height;
                double dx = e.X - x, dy = e.Y - y;
                double d = dx * dx + dy * dy;
                if (d < jarak) { jarak = d; titik = i; }
            }
            if (titik >= 0)
            {
                string label = titik < Label.Count ? Label[titik] + "  •  " : "";
                tooltip.Show(label + Nilai[titik].ToString("0.0", CultureInfo.GetCultureInfo("id-ID")) + "%", this, e.Location.X + 12, e.Location.Y + 12, 1800);
            }
            else tooltip.Hide(this);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            tooltip.Hide(this);
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);

            RectangleF plot = new RectangleF(42, 10, Width - 42 - 16, Height - 10 - 28);
            if (plot.Width < 30 || plot.Height < 30) return;

            // Garis bantu + angka sumbu Y
            using (Pen gp = new Pen(Color.FromArgb(232, 238, 234)))
            using (Font f = new Font("Segoe UI", 8F))
            using (SolidBrush tb = new SolidBrush(Tema.TeksRedup))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float y = plot.Bottom - plot.Height * i / 4f;
                    g.DrawLine(gp, plot.Left, y, plot.Right, y);
                    string t = (Maks * i / 4).ToString("0") + "%";
                    SizeF sz = g.MeasureString(t, f);
                    g.DrawString(t, f, tb, plot.Left - 6 - sz.Width, y - sz.Height / 2);
                }
            }

            int n = Nilai.Count;
            if (n < 1)
            {
                using (Font f = new Font("Segoe UI", 10F))
                using (SolidBrush b = new SolidBrush(Tema.TeksRedup))
                using (StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                })
                    g.DrawString("Tidak ada data pada rentang ini", f, b, plot, sf);
                return;
            }

            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float x = n == 1
                    ? plot.Left + plot.Width / 2
                    : plot.Left + plot.Width * i / (n - 1f);
                double v = Math.Max(0, Math.Min(Maks, Nilai[i]));
                float y = plot.Bottom - (float)(v / Maks) * plot.Height;
                pts[i] = new PointF(x, y);
            }

            if (n >= 2)
            {
                float lebarTerlihat = Math.Max(1f, plot.Width * kemajuanGaris);
                g.SetClip(new RectangleF(plot.Left - 4, plot.Top - 4, lebarTerlihat + 8, plot.Height + 8));

                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddCurve(pts, 0.4f);
                    area.AddLine(pts[n - 1].X, pts[n - 1].Y, pts[n - 1].X, plot.Bottom);
                    area.AddLine(pts[n - 1].X, plot.Bottom, pts[0].X, plot.Bottom);
                    area.CloseFigure();
                    using (LinearGradientBrush lb = new LinearGradientBrush(
                        plot, Color.FromArgb(80, Warna), Color.FromArgb(0, Warna),
                        LinearGradientMode.Vertical))
                        g.FillPath(lb, area);
                }

                using (Pen lp = new Pen(Warna, 3f))
                {
                    lp.LineJoin = LineJoin.Round;
                    g.DrawCurve(lp, pts, 0.4f);
                }
                g.ResetClip();
            }

            // Titik data
            if (n <= 14)
            {
                foreach (PointF pt in pts)
                {
                    g.FillEllipse(Brushes.White, pt.X - 5, pt.Y - 5, 10, 10);
                    using (Pen ring = new Pen(Warna, 2.5f))
                        g.DrawEllipse(ring, pt.X - 5, pt.Y - 5, 10, 10);
                }
            }

            // Label sumbu X
            int langkah = (int)Math.Ceiling(n / 7.0);
            using (Font f = new Font("Segoe UI", 8F))
            using (SolidBrush tb = new SolidBrush(Tema.TeksRedup))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                for (int i = 0; i < n && i < Label.Count; i += langkah)
                    g.DrawString(Label[i], f, tb, pts[i].X, plot.Bottom + 8, sf);
            }
        }
    }
}