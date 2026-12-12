using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MultiChrome
{
    internal static class Gambar
    {
        public static GraphicsPath KotakMembulat(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath TabMembulat(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            return path;
        }
    }


    // Tombol membulat digambar sendiri: hover menyala, bisa gambar ikon power.
    internal class TombolBulat : Button
    {
        public int Radius = 10;
        public Color WarnaGaris = Color.Empty;
        public Color WarnaHover = Color.Empty;
        public bool GambarPower;
        public bool GambarGlobe;
        public bool GambarSampah;
        public bool GambarPensil;
        public bool GambarPin;
        public bool GambarKamera;
        public bool GambarFokus;
        public bool TanpaLatar;
        public bool TitikAktif;
        public bool RataKiri;
        public Color LatarBelakang = Color.Empty;
        private bool _hover;
        private bool _tekan;

        public TombolBulat()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Color.Transparent;
            FlatAppearance.MouseDownBackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _tekan = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _tekan = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _tekan = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (LatarBelakang != Color.Empty)
                using (var brush = new SolidBrush(LatarBelakang))
                    g.FillRectangle(brush, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int r = Math.Min(Radius, Math.Min(Width, Height) / 2);
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);

            if (TanpaLatar)
            {
                if (_hover && Enabled)
                    using (var path = Gambar.KotakMembulat(rect, r))
                    using (var brush = new SolidBrush(Color.FromArgb(_tekan ? 52 : 32, 150, 162, 182)))
                        g.FillPath(brush, path);
            }
            else
            {
                Color latar = BackColor;
                if (_hover && Enabled)
                    latar = WarnaHover != Color.Empty ? WarnaHover
                        : latar != Color.Transparent ? Palet.Campur(latar, Color.White, 0.16f)
                        : Color.FromArgb(70, 84, 110);
                if (_tekan && Enabled && latar != Color.Transparent)
                    latar = Palet.Campur(latar, Color.Black, 0.12f);

                if (latar != Color.Transparent)
                    using (var path = Gambar.KotakMembulat(rect, r))
                    using (var brush = new SolidBrush(latar))
                        g.FillPath(brush, path);
            }

            if (!TanpaLatar && WarnaGaris != Color.Empty)
                using (var path = Gambar.KotakMembulat(rect, r))
                using (var pen = new Pen(WarnaGaris, 1f))
                    g.DrawPath(pen, path);

            Color warnaTeks = Enabled ? ForeColor : Color.FromArgb(110, ForeColor);

            if (GambarGlobe)
            {
                int d = Math.Min(Width, Height) - 20;
                var kotak = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
                using (var pen = new Pen(warnaTeks, 1.8f))
                {
                    g.DrawEllipse(pen, kotak);
                    g.DrawEllipse(pen, kotak.X + d * 0.28f, kotak.Y, d * 0.44f, d);
                    g.DrawLine(pen, kotak.X, kotak.Y + d / 2f, kotak.X + d, kotak.Y + d / 2f);
                }
                if (TitikAktif)
                    using (var brush = new SolidBrush(Color.FromArgb(74, 222, 128)))
                        g.FillEllipse(brush, Width - 11, Height - 11, 7, 7);
                return;
            }

            if (GambarPensil)
            {
                float cx = Width / 2f, cy = Height / 2f;
                using (var pen = new Pen(warnaTeks, 1.8f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLine(pen, cx - 5, cy + 5, cx + 3.5f, cy - 3.5f);
                    g.DrawLine(pen, cx + 3.5f, cy - 3.5f, cx + 5.5f, cy - 5.5f);
                    g.DrawLine(pen, cx + 5.5f, cy - 5.5f, cx + 7, cy - 4);
                    g.DrawLine(pen, cx - 5, cy + 5, cx - 6, cy + 7);
                    g.DrawLine(pen, cx - 6, cy + 7, cx - 3, cy + 6);
                    g.DrawLine(pen, cx - 3, cy + 6, cx + 5, cy - 2);
                }
                return;
            }

            if (GambarPin)
            {
                float cx = Width / 2f, cy = Height / 2f;
                using (var pen = new Pen(warnaTeks, 1.8f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLine(pen, cx - 4, cy - 6, cx + 4, cy - 6);
                    g.DrawLine(pen, cx - 4, cy - 6, cx - 2.5f, cy);
                    g.DrawLine(pen, cx + 4, cy - 6, cx + 2.5f, cy);
                    g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
                    g.DrawLine(pen, cx, cy, cx, cy + 7);
                }
                return;
            }

            if (GambarKamera)
            {
                float cx = Width / 2f, cy = Height / 2f;
                using (var pen = new Pen(warnaTeks, 1.8f))
                {
                    pen.LineJoin = LineJoin.Round;
                    using (var path = Gambar.KotakMembulat(
                        new Rectangle((int)cx - 8, (int)cy - 5, 16, 11), 3))
                        g.DrawPath(pen, path);
                    g.DrawLine(pen, cx - 4, cy - 6, cx - 2.5f, cy - 9);
                    g.DrawLine(pen, cx - 2.5f, cy - 9, cx + 2.5f, cy - 9);
                    g.DrawLine(pen, cx + 2.5f, cy - 9, cx + 4, cy - 6);
                    g.DrawEllipse(pen, cx - 3, cy - 3, 6, 6);
                }
                return;
            }

            if (GambarFokus)
            {
                float cx = Width / 2f, cy = Height / 2f;
                using (var pen = new Pen(warnaTeks, 1.9f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - 6.5f, cy - 2.5f, cx - 6.5f, cy - 6.5f);
                    g.DrawLine(pen, cx - 6.5f, cy - 6.5f, cx - 2.5f, cy - 6.5f);
                    g.DrawLine(pen, cx + 2.5f, cy - 6.5f, cx + 6.5f, cy - 6.5f);
                    g.DrawLine(pen, cx + 6.5f, cy - 6.5f, cx + 6.5f, cy - 2.5f);
                    g.DrawLine(pen, cx + 6.5f, cy + 2.5f, cx + 6.5f, cy + 6.5f);
                    g.DrawLine(pen, cx + 6.5f, cy + 6.5f, cx + 2.5f, cy + 6.5f);
                    g.DrawLine(pen, cx - 2.5f, cy + 6.5f, cx - 6.5f, cy + 6.5f);
                    g.DrawLine(pen, cx - 6.5f, cy + 6.5f, cx - 6.5f, cy + 2.5f);
                }
                return;
            }

            if (GambarSampah)
            {
                float cx = Width / 2f, cy = Height / 2f;
                using (var pen = new Pen(warnaTeks, 1.8f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - 5.5f, cy - 5, cx + 5.5f, cy - 5);
                    g.DrawLine(pen, cx - 2.5f, cy - 7.5f, cx + 2.5f, cy - 7.5f);
                    g.DrawLine(pen, cx - 4.5f, cy - 5, cx - 3.5f, cy + 6.5f);
                    g.DrawLine(pen, cx + 4.5f, cy - 5, cx + 3.5f, cy + 6.5f);
                    g.DrawLine(pen, cx - 3.5f, cy + 6.5f, cx + 3.5f, cy + 6.5f);
                    g.DrawLine(pen, cx - 1.6f, cy - 1.5f, cx - 1.3f, cy + 4);
                    g.DrawLine(pen, cx + 1.6f, cy - 1.5f, cx + 1.3f, cy + 4);
                }
                return;
            }

            if (GambarPower)
            {
                int d = Math.Min(Width, Height) - 22;
                var kotak = new RectangleF((Width - d) / 2f, (Height - d) / 2f + 1, d, d);
                using (var pen = new Pen(warnaTeks, 2.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, kotak, -55, 290);
                    g.DrawLine(pen, Width / 2f, kotak.Y - 2, Width / 2f, kotak.Y + d * 0.42f);
                }
                return;
            }

            int xTeks = 0;
            if (Image != null)
            {
                int yImg = (Height - Image.Height) / 2;
                g.DrawImage(Image, Padding.Left + 2, yImg, Image.Width, Image.Height);
                xTeks = Padding.Left + Image.Width + 4;
            }
            var sf = new StringFormat
            {
                Alignment = RataKiri ? StringAlignment.Near : StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            using (var brush = new SolidBrush(warnaTeks))
                g.DrawString(Text, Font, brush,
                    new RectangleF(xTeks, 0, Width - xTeks - (RataKiri ? 4 : 0), Height), sf);
        }
    }

    // Wadah kolom alamat bentuk pill.
    internal class KotakPill : Panel
    {
        public Palet Palet;
        public bool Fokus;
        public Color LatarBelakang = Color.Empty;
        public KotakPill() { DoubleBuffered = true; BackColor = Color.Transparent; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Palet == null) return;
            var g = e.Graphics;
            if (LatarBelakang != Color.Empty)
                using (var brush = new SolidBrush(LatarBelakang))
                    g.FillRectangle(brush, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Gambar.KotakMembulat(rect, Height / 2))
            using (var brush = new SolidBrush(Palet.KotakAlamat))
                g.FillPath(brush, path);
            using (var path = Gambar.KotakMembulat(rect, Height / 2))
            using (var pen = new Pen(Fokus ? Palet.Aksen : Palet.Garis, Fokus ? 1.8f : 1f))
                g.DrawPath(pen, path);
        }
    }

    // Notifikasi kecil di pojok kanan bawah, hilang sendiri.
    internal class FormToast : Form
    {
        private readonly Timer _timer = new Timer { Interval = 30 };
        private int _tahap; // 0 masuk, 1 diam, 2 keluar
        private int _diam;
        public Action AksiKlik;

        public FormToast(string teks, Palet palet)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Opacity = 0;
            BackColor = palet != null ? palet.Toolbar : Color.FromArgb(38, 45, 60);
            Size = new Size(340, 54);
            Cursor = Cursors.Hand;

            var label = new Label
            {
                Text = teks,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10f),
                ForeColor = palet != null ? palet.Teks : Color.White,
                Padding = new Padding(16, 0, 12, 0)
            };
            label.Click += (s, e) => Klik();
            Click += (s, e) => Klik();
            Controls.Add(label);

            _timer.Tick += (s, e) =>
            {
                if (_tahap == 0)
                {
                    Opacity = Math.Min(0.97, Opacity + 0.14);
                    if (Opacity >= 0.97) _tahap = 1;
                }
                else if (_tahap == 1)
                {
                    if (++_diam > 95) _tahap = 2;
                }
                else
                {
                    Opacity -= 0.12;
                    if (Opacity <= 0) { _timer.Stop(); Close(); }
                }
            };
        }

        private void Klik()
        {
            if (AksiKlik != null) AksiKlik();
            _tahap = 2;
        }

        public void TampilkanDi(Rectangle areaKerja)
        {
            Location = new Point(areaKerja.Right - Width - 18, areaKerja.Bottom - Height - 18);
            Show();
            _timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }
    }

    // Baris satu akun di sidebar (digambar sendiri: avatar, nama, status, tombol ikon).
    internal class BarisAkun : Panel
    {
        public AkunData Data;
        public bool Menyala;
        public bool Aktif;
        public string NegaraVpn;
        public bool ModeSempit;
        public Palet Palet;
        public float Skala = 1f;
        public Color LatarSidebar = Color.Empty;

        public event EventHandler KlikUbah;
        public event EventHandler KlikOff;
        public event EventHandler KlikHapus;
        public event EventHandler KlikVpn;

        private readonly TombolBulat _btnVpn;
        private readonly TombolBulat _btnUbah;
        private readonly TombolBulat _btnOff;
        private readonly TombolBulat _btnHapus;
        public Image FotoProfil;
        private bool _hover;

        public BarisAkun()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            _btnVpn = BuatTombolIkon("", 9f, true);
            _btnVpn.GambarGlobe = true;
            _btnUbah = BuatTombolIkon("", 12f, false);
            _btnUbah.GambarPensil = true;
            _btnOff = BuatTombolIkon("", 12f, false);
            _btnOff.GambarPower = true;
            _btnHapus = BuatTombolIkon("", 11f, false);
            _btnHapus.GambarSampah = true;

            _btnVpn.Click += (s, e) => { if (KlikVpn != null) KlikVpn(this, EventArgs.Empty); };
            _btnUbah.Click += (s, e) => { if (KlikUbah != null) KlikUbah(this, EventArgs.Empty); };
            _btnOff.Click += (s, e) => { if (KlikOff != null) KlikOff(this, EventArgs.Empty); };
            _btnHapus.Click += (s, e) => { if (KlikHapus != null) KlikHapus(this, EventArgs.Empty); };

            Controls.Add(_btnVpn);
            Controls.Add(_btnUbah);
            Controls.Add(_btnOff);
            Controls.Add(_btnHapus);

            MouseEnter += (s, e) => { _hover = true; SegarkanWarnaDasar(); Invalidate(); };
            MouseLeave += (s, e) => { _hover = false; SegarkanWarnaDasar(); Invalidate(); };
        }

        private void SegarkanWarnaDasar()
        {
            if (Palet == null) return;
            Color dasar = Aktif ? WarnaUtama()
                : _hover ? Palet.Campur(LatarSidebar, Palet.BarisHover, 0.65f)
                : LatarSidebar;
            BackColor = dasar;
            _btnVpn.LatarBelakang = dasar;
            _btnUbah.LatarBelakang = dasar;
            _btnOff.LatarBelakang = dasar;
            _btnHapus.LatarBelakang = dasar;
            _btnVpn.Invalidate(); _btnUbah.Invalidate();
            _btnOff.Invalidate(); _btnHapus.Invalidate();
        }

        private TombolBulat BuatTombolIkon(string teks, float ukuran, bool tebal)
        {
            return new TombolBulat
            {
                Text = teks,
                Radius = 10,
                TanpaLatar = true,
                Font = new Font("Segoe UI", ukuran, tebal ? FontStyle.Bold : FontStyle.Regular)
            };
        }

        public Color WarnaUtama()
        {
            if (Data != null && !string.IsNullOrEmpty(Data.Warna))
                return Palet.WarnaAksen(Data.Warna);
            return Palet != null ? Palet.Aksen : Color.FromArgb(46, 125, 79);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && FotoProfil != null) { FotoProfil.Dispose(); FotoProfil = null; }
            base.Dispose(disposing);
        }

        public void AturTooltip(ToolTip tip)
        {
            tip.SetToolTip(_btnVpn, "VPN akun ini: klik untuk pilih negara / matikan");
            tip.SetToolTip(_btnUbah, "Ganti nama akun");
            tip.SetToolTip(_btnOff, "Matikan browser akun ini (login tetap tersimpan)");
            tip.SetToolTip(_btnHapus, "Hapus akun + login tersimpannya");
            if (ModeSempit && Data != null)
                tip.SetToolTip(this, Data.Nama + (Menyala ? " (menyala)" : " (off)"));
        }

        public void Segarkan()
        {
            bool tampilTombol = !ModeSempit;
            _btnVpn.Visible = tampilTombol;
            _btnUbah.Visible = tampilTombol;
            _btnOff.Visible = tampilTombol;
            _btnHapus.Visible = tampilTombol;
            _btnOff.Enabled = Menyala;

            if (tampilTombol && Palet != null)
            {
                int h = 34;
                int y = (Height - h) / 2;
                int x = Width - 10;
                x -= 30; _btnHapus.SetBounds(x, y, 30, h); x -= 2;
                x -= 30; _btnOff.SetBounds(x, y, 30, h); x -= 2;
                x -= 30; _btnUbah.SetBounds(x, y, 30, h); x -= 2;
                x -= 30; _btnVpn.SetBounds(x, y, 30, h);

                bool vpn = Data != null && Data.Vpn;
                SegarkanWarnaDasar();
                Color garisBtn = Aktif ? Color.FromArgb(120, 255, 255, 255) : Palet.Garis;
                Color hoverBtn = Aktif ? Palet.Campur(WarnaUtama(), Color.White, 0.22f) : Palet.BarisHover;

                _btnVpn.BackColor = Color.Transparent;
                _btnVpn.ForeColor = Aktif ? Color.White : vpn ? WarnaUtama() : Palet.TeksRedup;
                _btnVpn.TitikAktif = vpn;

                _btnUbah.BackColor = Color.Transparent;
                _btnUbah.ForeColor = Aktif ? Color.White : Palet.TeksRedup;

                _btnOff.BackColor = Color.Transparent;
                _btnOff.ForeColor = Menyala ? Color.FromArgb(255, 193, 7) : Palet.TeksMati;

                _btnHapus.BackColor = Color.Transparent;
                _btnHapus.ForeColor = Color.FromArgb(255, 107, 107);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Palet == null || Data == null) return;
            var g = e.Graphics;
            if (LatarSidebar != Color.Empty)
                using (var brush = new SolidBrush(LatarSidebar))
                    g.FillRectangle(brush, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var rect = new Rectangle(2, 1, Width - 5, Height - 3);
            Color latar = Aktif ? WarnaUtama()
                : _hover ? Palet.Campur(LatarSidebar, Palet.BarisHover, 0.65f)
                : LatarSidebar;

            if (Aktif)
            {
                using (var path = Gambar.KotakMembulat(rect, 14))
                using (var brush = new SolidBrush(WarnaUtama()))
                    g.FillPath(brush, path);
            }
            else if (_hover)
            {
                using (var path = Gambar.KotakMembulat(rect, 14))
                using (var brush = new SolidBrush(Palet.Campur(LatarSidebar, Palet.BarisHover, 0.65f)))
                    g.FillPath(brush, path);
            }

            // Avatar lingkaran + inisial
            int dAvatar = ModeSempit ? 34 : 38;
            int xAvatar = ModeSempit ? (Width - dAvatar) / 2 : 10;
            int yAvatar = (Height - dAvatar) / 2;
            if (FotoProfil != null)
            {
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(xAvatar, yAvatar, dAvatar, dAvatar);
                    var klipLama = g.Clip;
                    g.SetClip(path);
                    g.DrawImage(FotoProfil, xAvatar, yAvatar, dAvatar, dAvatar);
                    g.Clip = klipLama;
                }
            }
            else
            {
                using (var brush = new SolidBrush(Palet.AvatarUntuk(Data.Id)))
                    g.FillEllipse(brush, xAvatar, yAvatar, dAvatar, dAvatar);

                string inisial = "?";
                if (!string.IsNullOrWhiteSpace(Data.Nama))
                    inisial = Data.Nama.Trim().Substring(0, 1).ToUpperInvariant();
                using (var font = new Font("Segoe UI", (ModeSempit ? 13f : 14f) * Skala, FontStyle.Bold))
                using (var brush = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(inisial, font, brush, new RectangleF(xAvatar, yAvatar, dAvatar, dAvatar), sf);
                }
            }
            // Titik status di pojok avatar
            int dTitik = 11;
            int xTitik = xAvatar + dAvatar - dTitik + 1;
            int yTitik = yAvatar + dAvatar - dTitik + 1;
            using (var brush = new SolidBrush(Menyala ? Color.FromArgb(74, 222, 128) : Color.FromArgb(148, 163, 184)))
                g.FillEllipse(brush, xTitik, yTitik, dTitik, dTitik);
            using (var pen = new Pen(latar, 2f))
                g.DrawEllipse(pen, xTitik, yTitik, dTitik, dTitik);

            if (ModeSempit) return;

            int xTeks = xAvatar + dAvatar + 10;
            int lebarTeks = Math.Max(30, Width - xTeks - 138);
            Color warnaNama = Aktif ? Color.White : (Menyala ? Palet.Teks : Palet.TeksMati);
            Color warnaSub = Aktif ? Color.FromArgb(230, 240, 230) : Palet.TeksRedup;

            using (var font = new Font("Segoe UI", 10.5f * Skala, Aktif ? FontStyle.Bold : FontStyle.Regular))
            using (var brush = new SolidBrush(warnaNama))
            {
                var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                g.DrawString(Data.Nama, font, brush, new RectangleF(xTeks, 7, lebarTeks, 22), sf);
            }

            string sub = Menyala ? "Menyala" : "Off";
            if (Data.Vpn)
                sub += " • VPN" + (string.IsNullOrEmpty(NegaraVpn) ? "" : " " + NegaraVpn);
            using (var font = new Font("Segoe UI", 8.5f * Skala))
            using (var brush = new SolidBrush(warnaSub))
            {
                var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                g.DrawString(sub, font, brush, new RectangleF(xTeks, 31, lebarTeks, 18), sf);
            }
        }
    }

    // Kepala grup akun (bisa dilipat).
    internal class KepalaGrup : Panel
    {
        public string NamaGrup;
        public int Jumlah;
        public bool Terlipat;
        public Palet Palet;
        public float Skala = 1f;
        public Color LatarSidebar = Color.Empty;

        public KepalaGrup()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Palet == null) return;
            var g = e.Graphics;
            if (LatarSidebar != Color.Empty)
                using (var brush = new SolidBrush(LatarSidebar))
                    g.FillRectangle(brush, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            string teks = (Terlipat ? "▸ " : "▾ ") + NamaGrup + "  (" + Jumlah + ")";
            using (var font = new Font("Segoe UI", 9.5f * Skala, FontStyle.Bold))
            using (var brush = new SolidBrush(Palet.TeksRedup))
                g.DrawString(teks, font, brush, new PointF(10, (Height - font.Height) / 2f));
        }
    }

    // Satu tab di tab bar.
    internal class TabKontrol : Panel
    {
        public string Judul = "Tab baru";
        public Image Favicon;
        public bool Aktif;
        public Palet Palet;
        public Color LatarTabBar = Color.Empty;

        public event EventHandler KlikTab;
        public event EventHandler TutupTab;

        private bool _hover;
        private bool _hoverTutup;

        public TabKontrol()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            MouseEnter += (s, e) => { _hover = true; Invalidate(); };
            MouseLeave += (s, e) => { _hover = false; _hoverTutup = false; Invalidate(); };
            MouseMove += (s, e) =>
            {
                bool ht = e.X >= Width - 26;
                if (ht != _hoverTutup) { _hoverTutup = ht; Invalidate(); }
            };
            MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Middle)
                {
                    if (TutupTab != null) TutupTab(this, EventArgs.Empty);
                }
                else if (e.Button == MouseButtons.Left)
                {
                    if (e.X >= Width - 26)
                    {
                        if (TutupTab != null) TutupTab(this, EventArgs.Empty);
                    }
                    else if (KlikTab != null) KlikTab(this, EventArgs.Empty);
                }
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Palet == null) return;
            var g = e.Graphics;
            if (LatarTabBar != Color.Empty)
                using (var brush = new SolidBrush(LatarTabBar))
                    g.FillRectangle(brush, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 2, Width - 1, Height - 2);
            Color latar = Aktif ? Palet.TabAktif
                : _hover ? Palet.Campur(Palet.TabTidakAktif, Palet.TabAktif, 0.5f)
                : Palet.TabTidakAktif;
            using (var path = Gambar.TabMembulat(rect, 10))
            using (var brush = new SolidBrush(latar))
                g.FillPath(brush, path);

            int x = 8;
            if (Favicon != null)
            {
                try { g.DrawImage(Favicon, x, (Height - 16) / 2 + 1, 16, 16); }
                catch { /* abaikan */ }
                x += 21;
            }

            using (var font = new Font("Segoe UI", 9.5f, Aktif ? FontStyle.Bold : FontStyle.Regular))
            using (var brush = new SolidBrush(Palet.Teks))
            {
                var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
                g.DrawString(Judul, font, brush, new RectangleF(x, 2, Math.Max(10, Width - x - 26), Height - 2), sf);
            }

            if (_hoverTutup)
                using (var brush = new SolidBrush(Color.FromArgb(220, 38, 38)))
                    g.FillEllipse(brush, Width - 25, (Height - 18) / 2 + 1, 18, 18);
            using (var font = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (var brush = new SolidBrush(_hoverTutup ? Color.White : Palet.TeksRedup))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("✕", font, brush, new RectangleF(Width - 26, 2, 22, Height - 2), sf);
            }
        }
    }
}
