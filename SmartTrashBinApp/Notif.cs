using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SmartTrashBinApp
{
    public enum NotifType { Sukses, Error, Peringatan, Info, Tanya }

    // Pengganti MessageBox.Show
    //   Notif.Tampil(this, "Judul", "Pesan", NotifType.Sukses);
    //   if (Notif.Konfirmasi(this, "Judul", "Yakin?")) { ... }
    public static class Notif
    {
        public static void Tampil(IWin32Window pemilik, string judul,
            string pesan, NotifType tipe = NotifType.Info)
        {
            using (NotifForm f = new NotifForm(judul, pesan, tipe, "OK", null))
                f.Munculkan(pemilik);
        }

        public static bool Konfirmasi(IWin32Window pemilik, string judul,
            string pesan, string ya = "Ya", string tidak = "Batal",
            NotifType tipe = NotifType.Tanya)
        {
            using (NotifForm f = new NotifForm(judul, pesan, tipe, ya, tidak))
                return f.Munculkan(pemilik) == DialogResult.OK;
        }
    }

    public class NotifForm : Form
    {
        private readonly Color warna;
        private readonly string glyph;
        private readonly Font fJudul = new Font("Segoe UI", 14F, FontStyle.Bold);
        private readonly Font fPesan = new Font("Segoe UI", 10.5F);
        private Timer fade;

        private const TextFormatFlags Flags =
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

        public NotifForm(string judul, string pesan, NotifType tipe,
            string teksOk, string teksBatal)
        {
            switch (tipe)
            {
                case NotifType.Sukses:
                    warna = Color.FromArgb(13, 130, 76); glyph = "\uE73E"; break;
                case NotifType.Error:
                    warna = Color.FromArgb(199, 59, 59); glyph = "\uE711"; break;
                case NotifType.Peringatan:
                    warna = Color.FromArgb(225, 139, 32); glyph = "\uE7BA"; break;
                case NotifType.Tanya:
                    warna = Color.FromArgb(48, 99, 175); glyph = "\uE897"; break;
                default:
                    warna = Color.FromArgb(48, 99, 175); glyph = "\uE946"; break;
            }

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.White;
            DoubleBuffered = true;
            Opacity = 0;

            const int lebarForm = 470;
            const int xTeks = 104;
            int lebarTeks = lebarForm - xTeks - 30;

            Size ukuran = TextRenderer.MeasureText(
                pesan, fPesan, new Size(lebarTeks, 0), Flags);
            int tinggiPesan = Math.Max(ukuran.Height + 4, 36);

            Label lblJudul = new Label
            {
                Text = judul,
                Font = fJudul,
                ForeColor = Color.FromArgb(35, 55, 48),
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(xTeks, 30, lebarTeks, 30)
            };
            Controls.Add(lblJudul);

            Label lblPesan = new Label
            {
                Text = pesan,
                Font = fPesan,
                ForeColor = Color.FromArgb(95, 110, 102),
                BackColor = Color.Transparent,
                AutoSize = false,
                Bounds = new Rectangle(xTeks, 66, lebarTeks, tinggiPesan)
            };
            Controls.Add(lblPesan);

            int yTombol = Math.Max(66 + tinggiPesan + 26, 120);
            ClientSize = new Size(lebarForm, yTombol + 40 + 26);

            Button btnOk = BuatTombol(teksOk, true);
            btnOk.Location = new Point(lebarForm - 30 - 120, yTombol);
            btnOk.DialogResult = DialogResult.OK;
            Controls.Add(btnOk);
            AcceptButton = btnOk;
            CancelButton = btnOk;

            if (teksBatal != null)
            {
                Button btnBatal = BuatTombol(teksBatal, false);
                btnBatal.Location = new Point(btnOk.Left - 12 - 120, yTombol);
                btnBatal.DialogResult = DialogResult.Cancel;
                Controls.Add(btnBatal);
                CancelButton = btnBatal;
            }

            using (GraphicsPath p = UI.RoundRect(
                new Rectangle(0, 0, Width, Height), 16))
                Region = new Region(p);
        }

        private Button BuatTombol(string teks, bool utama)
        {
            Button b = new Button
            {
                Text = teks,
                Size = new Size(120, 40),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = true,
                Visible = true,
                UseVisualStyleBackColor = false,
                BackColor = utama ? warna : Color.White,
                ForeColor = utama ? Color.White : Color.FromArgb(80, 95, 88)
            };
            b.FlatAppearance.BorderSize = 0;
            UI.Bulatkan(b, 10, utama ? (Color?)null : Color.FromArgb(205, 215, 210));
            return b;
        }

        // Tampil di tengah jendela pemilik, return hasil dialog.
        public DialogResult Munculkan(IWin32Window pemilik)
        {
            Control c = pemilik as Control;
            if (c != null)
            {
                Control atas = c.TopLevelControl ?? c;
                Rectangle b = atas.Bounds;
                if (!(atas is Form)) b = atas.RectangleToScreen(atas.ClientRectangle);
                Location = new Point(b.X + (b.Width - Width) / 2,
                                     b.Y + (b.Height - Height) / 2);
            }
            else
            {
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.X + (area.Width - Width) / 2,
                                     area.Y + (area.Height - Height) / 2);
            }

            return pemilik != null ? ShowDialog(pemilik) : ShowDialog();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            fade = new Timer { Interval = 15 };
            fade.Tick += (s, ev) =>
            {
                Opacity += 0.15;
                if (Opacity >= 1) { Opacity = 1; fade.Stop(); }
            };
            fade.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (GraphicsPath p = UI.RoundRect(
                new Rectangle(0, 0, Width - 1, Height - 1), 16))
            {
                g.SetClip(p);
                using (SolidBrush br = new SolidBrush(warna))
                    g.FillRectangle(br, 0, 0, Width, 6);
                g.ResetClip();

                using (Pen pen = new Pen(Color.FromArgb(205, 215, 210), 1))
                    g.DrawPath(pen, p);
            }

            using (SolidBrush halo = new SolidBrush(Color.FromArgb(40, warna)))
                g.FillEllipse(halo, 28, 30, 60, 60);
            using (SolidBrush inti = new SolidBrush(warna))
                g.FillEllipse(inti, 36, 38, 44, 44);

            using (Font f = new Font(UI.IconFont, 17F))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                g.DrawString(glyph, f, Brushes.White, new RectangleF(36, 38, 44, 44), sf);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && fade != null) fade.Dispose();
            base.Dispose(disposing);
        }
    }
}