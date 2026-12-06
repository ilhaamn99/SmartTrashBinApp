using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public static class AppBrand
    {
        public static readonly Color HijauUtama = Color.FromArgb(20, 91, 59);
        public static readonly Color HijauTua = Color.FromArgb(13, 79, 49);
        public static readonly Color HijauTerang = Color.FromArgb(46, 204, 113);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        /// <summary>
        /// Menggambar logo vektor Smart Trash Bin ke Bitmap ukuran bebas.
        /// </summary>
        public static Bitmap GambarLogo(int size, bool denganBackgroundKotak = true)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float s = size / 64f; // Skala dasar 64x64

                // 1. Kotak membulat hijau (untuk Title Bar & Taskbar)
                if (denganBackgroundKotak)
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(
                        new Rectangle(0, 0, size, size), HijauUtama, HijauTua, 45f))
                    using (GraphicsPath path = RoundRect(new RectangleF(2 * s, 2 * s, 60 * s, 60 * s), 14 * s))
                    {
                        g.FillPath(bg, path);
                    }
                }

                // 2. Gelombang Sinyal IoT / WiFi di atas tong
                using (Pen wifiPen = new Pen(HijauTerang, Math.Max(2f, 3.2f * s)))
                {
                    wifiPen.StartCap = LineCap.Round;
                    wifiPen.EndCap = LineCap.Round;
                    g.DrawArc(wifiPen, 19 * s, 9 * s, 26 * s, 14 * s, 205, 130);
                    g.DrawArc(wifiPen, 24 * s, 14.5f * s, 16 * s, 9 * s, 205, 130);
                }

                // 3. Tutup & Pegangan Tong Sampah (Putih Bersih)
                using (SolidBrush putih = new SolidBrush(Color.White))
                using (SolidBrush putihLembut = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                {
                    // Pegangan tutup
                    using (GraphicsPath handle = RoundRect(new RectangleF(27 * s, 21 * s, 10 * s, 3.5f * s), 1.5f * s))
                        g.FillPath(putih, handle);

                    // Tutup tong
                    using (GraphicsPath lid = RoundRect(new RectangleF(16 * s, 24 * s, 32 * s, 4.5f * s), 2 * s))
                        g.FillPath(putih, lid);

                    // Badan tong (trapesium)
                    PointF[] body =
                    {
                        new PointF(19.5f * s, 30.5f * s),
                        new PointF(44.5f * s, 30.5f * s),
                        new PointF(41.5f * s, 53.5f * s),
                        new PointF(22.5f * s, 53.5f * s)
                    };
                    g.FillPolygon(putihLembut, body);
                }

                // 4. Garis indikator sensor & aksen hijau pada tong
                using (Pen garisTong = new Pen(HijauUtama, Math.Max(1.8f, 2.4f * s)))
                {
                    garisTong.StartCap = LineCap.Round;
                    garisTong.EndCap = LineCap.Round;
                    g.DrawLine(garisTong, 27 * s, 36 * s, 28 * s, 48 * s);
                    g.DrawLine(garisTong, 32 * s, 36 * s, 32 * s, 48 * s);
                    g.DrawLine(garisTong, 37 * s, 36 * s, 36 * s, 48 * s);
                }

                // 5. Titik sensor IoT hijau terang di bagian depan tutup
                using (SolidBrush dot = new SolidBrush(HijauTerang))
                {
                    g.FillEllipse(dot, 30 * s, 25.2f * s, 4 * s, 2.2f * s);
                }
            }
            return bmp;
        }

        /// <summary>
        /// Menerapkan ikon berlisensi ke Title Bar & Taskbar sebuah Form.
        /// </summary>
        public static void TerapkanIkonForm(Form form)
        {
            using (Bitmap bmp = GambarLogo(64, denganBackgroundKotak: true))
            {
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    form.Icon = (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        /// <summary>
        /// Mengekspor file .ico valid (multi-ukuran) agar bisa dipasang di Properties > Application > Icon (.exe).
        /// </summary>
        public static void SimpanFileIco(string filePath)
        {
            using (Bitmap bmp = GambarLogo(64, denganBackgroundKotak: true))
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                // Header ICO standar Windows (PNG-compressed)
                byte[] pngData;
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    pngData = ms.ToArray();
                }

                using (BinaryWriter bw = new BinaryWriter(fs))
                {
                    bw.Write((short)0);           // Reserved
                    bw.Write((short)1);           // Type: 1 = ICO
                    bw.Write((short)1);           // Jumlah gambar: 1
                    bw.Write((byte)64);           // Width
                    bw.Write((byte)64);           // Height
                    bw.Write((byte)0);            // Color palette
                    bw.Write((byte)0);            // Reserved
                    bw.Write((short)1);           // Color planes
                    bw.Write((short)32);          // Bits per pixel
                    bw.Write(pngData.Length);     // Ukuran data gambar
                    bw.Write(22);                 // Offset data (6 + 16)
                    bw.Write(pngData);
                }
            }
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}