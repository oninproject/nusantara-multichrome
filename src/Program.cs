using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace MultiChrome
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var pengaturan = Penyimpanan.Muat();
            string nama = string.IsNullOrWhiteSpace(pengaturan.NamaAplikasi)
                ? "Multi Chrome" : pengaturan.NamaAplikasi;
            var palet = Palet.Ambil(pengaturan.Tema, pengaturan.Aksen);

            var splash = new FormSplash(nama, palet);
            splash.Show();
            Application.DoEvents();

            var utama = new FormUtama();
            utama.Shown += (s, e) =>
            {
                var timer = new Timer { Interval = 650 };
                timer.Tick += (s2, e2) =>
                {
                    timer.Stop();
                    splash.Close();
                    splash.Dispose();
                };
                timer.Start();
            };
            Application.Run(utama);
        }
    }

    // Layar pembuka: logo M + nama aplikasi + bar berjalan.
    internal class FormSplash : Form
    {
        private readonly Palet _palet;
        private readonly Timer _timer = new Timer { Interval = 24 };
        private int _lebarBar;

        public FormSplash(string nama, Palet palet)
        {
            _palet = palet;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            Size = new Size(440, 300);
            DoubleBuffered = true;
            Opacity = 0;

            var logo = new PictureBox
            {
                Size = new Size(110, 110),
                Location = new Point((Width - 110) / 2, 42),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                    if (s != null) logo.Image = Image.FromStream(s);
            }
            catch { /* abaikan */ }
            Controls.Add(logo);

            var judul = new Label
            {
                Text = nama,
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                ForeColor = palet.Teks,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 164),
                Size = new Size(Width - 40, 40)
            };
            Controls.Add(judul);

            var sub = new Label
            {
                Text = "Semua akunmu, satu jendela.",
                Font = new Font("Segoe UI", 10f),
                ForeColor = palet.TeksRedup,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 206),
                Size = new Size(Width - 40, 24)
            };
            Controls.Add(sub);

            _timer.Tick += (s, e) =>
            {
                Opacity = Math.Min(1, Opacity + 0.16);
                _lebarBar = Math.Min(Width - 120, _lebarBar + 9);
                Invalidate(new Rectangle(60, 252, Width - 120, 8));
            };
            _timer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var brush = new LinearGradientBrush(ClientRectangle,
                       _palet.SidebarAtas, _palet.SidebarBawah, LinearGradientMode.Vertical))
                g.FillRectangle(brush, ClientRectangle);
            using (var pen = new Pen(_palet.Garis, 1f))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rel = new Rectangle(60, 254, Width - 120, 5);
            using (var path = Gambar.KotakMembulat(rel, 2))
            using (var brush = new SolidBrush(_palet.Baris))
                g.FillPath(brush, path);
            if (_lebarBar > 4)
            {
                var isi = new Rectangle(60, 254, _lebarBar, 5);
                using (var path = Gambar.KotakMembulat(isi, 2))
                using (var brush = new LinearGradientBrush(isi,
                           Color.FromArgb(234, 67, 53), Color.FromArgb(66, 133, 244),
                           LinearGradientMode.Horizontal))
                    g.FillPath(brush, path);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
