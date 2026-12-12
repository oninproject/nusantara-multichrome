using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Media;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MultiChrome
{
    internal class TabRuntime
    {
        public WebView2 View;
        public string Judul = "Tab baru";
        public string Url;
        public Image Favicon;
        public bool Siap;
    }

    internal class AkunRuntime
    {
        public AkunData Data;
        public CoreWebView2Environment Env;
        public readonly List<TabRuntime> Tabs = new List<TabRuntime>();
        public int TabAktif;
        public bool SedangMemuat;
        public BarisAkun Baris;
        public string Ip;
        public string Negara;
        public Process Tunnel;
        public bool Menyala { get { return Env != null; } }
    }

    internal class PanelGradasi : Panel
    {
        public Palet Palet;
        public PanelGradasi() { DoubleBuffered = true; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Palet == null) { base.OnPaintBackground(e); return; }
            var g = e.Graphics;
            using (var brush = new SolidBrush(
                       Palet.Campur(Palet.SidebarAtas, Palet.SidebarBawah, 0.35f)))
                g.FillRectangle(brush, ClientRectangle);
            using (var pen = new Pen(Color.FromArgb(70, Palet.Aksen), 1f))
                g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
        }
    }

    internal partial class FormUtama : Form
    {
        private const int LebarPenuh = 360;
        private const int LebarSempit = 56;
        private const int TinggiTabBar = 40;
        private const int TinggiToolbar = 46;
        private const int TinggiFavBar = 36;

        private Pengaturan _p;
        private Palet _palet;
        private readonly List<AkunRuntime> _akun = new List<AkunRuntime>();
        private int _aktif = -1;

        // sidebar auto-mengecil
        private PanelGradasi _sidebar;
        private PictureBox _logo;
        private Label _judul;
        private Label _sub;
        private Button _btnPin;
        private Button _btnPengaturan;
        private FlowLayoutPanel _daftar;
        private Label _ringkasan;
        private Label _jamSidebar;
        private readonly Timer _timerDetik = new Timer { Interval = 1000 };
        private Button _btnTambah;
        private Panel _garisSisip;
        private int _lebarSidebar = LebarPenuh;
        private int _targetLebar = LebarPenuh;
        private bool _modeSempit;
        private bool _terkunci;
        private int _tickDiLuar;
        private readonly Timer _timerAnim = new Timer { Interval = 15 };
        private readonly Timer _timerHover = new Timer { Interval = 120 };
        private readonly Timer _timerSimpan = new Timer { Interval = 800 };
        private readonly ToolTip _tip = new ToolTip();

        // area kanan
        private Panel _tabBar;
        private FlowLayoutPanel _tabFlow;
        private Button _btnTabBaru;
        private Panel _toolbar;
        private Button _btnKembali, _btnMaju, _btnMuatUlang, _btnBintang, _btnScreenshot, _btnFokus;
        private KotakPill _kotakAlamat;
        private TextBox _alamat;
        private bool _modeFokus;
        private FormToast _toast;
        private Form _tirai;
        private Label _labelIp;
        private Panel _favBar;
        private FlowLayoutPanel _favFlow;
        private Panel _host;
        private Label _placeholder;

        // drag urutan akun
        private AkunRuntime _dragAkun;
        private Point _dragMulai;
        private bool _dragging;

        // layar penuh
        private bool _layarPenuh;
        private bool _layarPenuhDariHalaman;
        private FormWindowState _stateSebelum;
        private Rectangle _boundsSebelum;

        private static readonly HttpClient HttpLangsung = BuatHttp(false);
        private readonly Dictionary<string, Image> _cacheFavicon = new Dictionary<string, Image>();

        private static HttpClient BuatHttp(bool lewatProxy)
        {
            var handler = new HttpClientHandler();
            if (lewatProxy)
            {
                handler.UseProxy = true;
                handler.Proxy = new System.Net.WebProxy("socks5://127.0.0.1:1080");
            }
            else
            {
                handler.UseProxy = false;
            }
            var http = new HttpClient(handler);
            http.Timeout = TimeSpan.FromSeconds(8);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) MultiChrome");
            return http;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        private const int EM_SETCUEBANNER = 0x1501;

        public FormUtama()
        {
            _p = Penyimpanan.Muat();
            _palet = Palet.Ambil(_p.Tema, _p.Aksen);
            foreach (var d in _p.Akun) _akun.Add(new AkunRuntime { Data = d });

            Text = string.IsNullOrWhiteSpace(_p.NamaAplikasi) ? "Multi Chrome" : _p.NamaAplikasi;
            string hariIni = DateTime.Now.ToString("yyyy-MM-dd");
            if (_p.TanggalStatistik != hariIni)
            {
                _p.TanggalStatistik = hariIni;
                _p.DetikOnline = 0;
            }
            ClientSize = new Size(1320, 820);
            MinimumSize = new Size(980, 580);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10f);
            KeyPreview = true;
            Opacity = 0;

            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                    if (s != null) Icon = new Icon(s);
            }
            catch { /* abaikan */ }

            BangunSidebar();
            BangunAreaKanan();

            _timerAnim.Tick += TimerAnimTick;
            _timerHover.Tick += TimerHoverTick;
            _timerSimpan.Tick += (s, e) => { _timerSimpan.Stop(); SimpanSemua(); };
            Resize += (s, e) => LayoutUlang();
            KeyDown += FormKeyDown;
            FormClosing += (s, e) =>
            {
                SimpanSemua();
                foreach (var a in _akun) HentikanTunnel(a);
                HentikanTunnelCepat();
            };

            HalamanAwal.Tulis(_p, _palet);
            BangunDaftar();
            BangunFavorit();
            BangunTabBar();
            LayoutUlang();
            _timerHover.Start();
            _timerDetik.Tick += TimerDetikTick;
            _timerDetik.Start();
            TimerDetikTick(null, EventArgs.Empty);

            // Fade-in halus
            var fade = new Timer { Interval = 20 };
            fade.Tick += (s, e) =>
            {
                Opacity = Math.Min(1, Opacity + 0.12);
                if (Opacity >= 1) fade.Stop();
            };
            fade.Start();

            if (_akun.Count > 0) PilihAkun(0);
            else TampilkanPlaceholder("Belum ada akun.\r\nKlik \"+ Tambah Chrome\" di daftar kiri untuk menambah.");
        }

        private float Skala { get { return Bantu.SkalaHuruf(_p.Huruf); } }

        private Color WarnaSidebar()
        {
            return Palet.Campur(_palet.SidebarAtas, _palet.SidebarBawah, 0.35f);
        }

        // ================= sidebar =================

        private void BangunSidebar()
        {
            _sidebar = new PanelGradasi { Palet = _palet };

            _logo = new PictureBox
            {
                Size = new Size(52, 52),
                Location = new Point(14, 10),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png"))
                    if (s != null) _logo.Image = Image.FromStream(s);
            }
            catch { /* abaikan */ }

            _judul = new Label
            {
                Text = "CHROME",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _sub = new Label
            {
                Text = "Klik akun, browsernya terbuka di samping ini.",
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.Transparent
            };

            _btnPin = TombolHeader("");
            ((TombolBulat)_btnPin).GambarPin = true;
            _btnPin.Click += (s, e) =>
            {
                _terkunci = !_terkunci;
                TerapkanTemaKeKontrol();
                if (_terkunci) Lebarkan();
                TerapkanTemaKeKontrol();
            };
            _tip.SetToolTip(_btnPin, "Kunci daftar akun tetap terbuka (tidak auto-mengecil)");

            _btnPengaturan = TombolHeader("⚙");
            _btnPengaturan.Font = new Font("Segoe UI", 11f);
            _btnPengaturan.Click += (s, e) => BukaPengaturan();
            _tip.SetToolTip(_btnPengaturan, "Pengaturan tampilan");

            _daftar = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            _garisSisip = new Panel { Height = 3, Visible = false };
            _sidebar.Controls.Add(_garisSisip);

            _ringkasan = new Label
            {
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _btnTambah = new TombolBulat
            {
                Text = "+ Tambah Chrome",
                Radius = 12,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            };
            _btnTambah.Click += (s, e) => TambahAkun();

            _sidebar.Controls.Add(_logo);
            _sidebar.Controls.Add(_judul);
            _sidebar.Controls.Add(_sub);
            _sidebar.Controls.Add(_btnPin);
            _sidebar.Controls.Add(_btnPengaturan);
            _sidebar.Controls.Add(_daftar);
            _jamSidebar = new Label
            {
                Font = new Font("Segoe UI", 9f),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _sidebar.Controls.Add(_ringkasan);
            _sidebar.Controls.Add(_jamSidebar);
            _sidebar.Controls.Add(_btnTambah);
            Controls.Add(_sidebar);
        }

        private Button TombolHeader(string teks)
        {
            return new TombolBulat
            {
                Text = teks,
                Size = new Size(42, 34),
                Radius = 10,
                TanpaLatar = true,
                Font = new Font("Segoe UI", 9f)
            };
        }

        // ================= area kanan =================

        private void BangunAreaKanan()
        {
            _tabBar = new Panel();
            _tabFlow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Location = new Point(4, 2)
            };
            _btnTabBaru = new TombolBulat
            {
                Text = "+",
                Size = new Size(34, 34),
                Radius = 17,
                TanpaLatar = true,
                Font = new Font("Segoe UI", 14f)
            };
            _btnTabBaru.Click += (s, e) =>
            {
                var a = AkunAktif();
                if (a != null && a.Menyala) TabBaru(a, HalamanAwal.UrlFile, true);
            };
            _tip.SetToolTip(_btnTabBaru, "Tab baru (Ctrl+T)");
            _tabBar.Controls.Add(_tabFlow);
            _tabBar.Controls.Add(_btnTabBaru);

            _toolbar = new Panel();
            _btnKembali = TombolToolbar("←", 8, "Kembali");
            _btnMaju = TombolToolbar("→", 48, "Maju");
            _btnMuatUlang = TombolToolbar("↻", 88, "Muat ulang");
            _btnKembali.Click += (s, e) =>
            {
                var t = TabAktifRuntime();
                if (t != null && t.Siap && t.View.CoreWebView2.CanGoBack) t.View.CoreWebView2.GoBack();
            };
            _btnMaju.Click += (s, e) =>
            {
                var t = TabAktifRuntime();
                if (t != null && t.Siap && t.View.CoreWebView2.CanGoForward) t.View.CoreWebView2.GoForward();
            };
            _btnMuatUlang.Click += (s, e) =>
            {
                var t = TabAktifRuntime();
                if (t != null && t.Siap) t.View.CoreWebView2.Reload();
            };

            _kotakAlamat = new KotakPill { Palet = _palet, Location = new Point(132, 7), Size = new Size(600, 32) };
            _alamat = new TextBox
            {
                Location = new Point(16, 6),
                Size = new Size(568, 20),
                Font = new Font("Segoe UI", 11f),
                BorderStyle = BorderStyle.None
            };
            _alamat.Enter += (s, e) => { _kotakAlamat.Fokus = true; _kotakAlamat.Invalidate(); };
            _alamat.Leave += (s, e) => { _kotakAlamat.Fokus = false; _kotakAlamat.Invalidate(); };
            _kotakAlamat.Controls.Add(_alamat);
            _alamat.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    NavigasiDariAlamat();
                }
            };
            _alamat.HandleCreated += (s, e) =>
                SendMessage(_alamat.Handle, EM_SETCUEBANNER, IntPtr.Zero, "Ketik alamat atau pencarian…");

            _labelIp = new Label
            {
                Text = "IP: —",
                Font = new Font("Segoe UI", 9.5f),
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };
            _labelIp.Click += (s, e) =>
            {
                var a = AkunAktif();
                if (a != null && a.Menyala) RefreshIpAsync(a);
            };
            _tip.SetToolTip(_labelIp, "IP + negara akun aktif. Klik untuk cek ulang.");

            _btnBintang = TombolToolbar("★", 0, "Simpan halaman ini ke favorit");
            _btnBintang.Click += (s, e) => TambahFavoritDariHalaman();
            _btnScreenshot = TombolToolbar("", 0, "Screenshot halaman");
            ((TombolBulat)_btnScreenshot).GambarKamera = true;
            _btnScreenshot.Click += (s, e) => ScreenshotAsync();
            _btnFokus = TombolToolbar("", 0, "Mode fokus: sembunyikan semua bar (Esc untuk keluar)");
            ((TombolBulat)_btnFokus).GambarFokus = true;
            _btnFokus.Click += (s, e) => AturModeFokus(true);

            _toolbar.Controls.Add(_btnKembali);
            _toolbar.Controls.Add(_btnMaju);
            _toolbar.Controls.Add(_btnMuatUlang);
            _toolbar.Controls.Add(_kotakAlamat);
            _toolbar.Controls.Add(_labelIp);
            _toolbar.Controls.Add(_btnBintang);
            _toolbar.Controls.Add(_btnScreenshot);
            _toolbar.Controls.Add(_btnFokus);

            _favBar = new Panel();
            _favFlow = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Location = new Point(6, 3)
            };
            _favBar.Controls.Add(_favFlow);

            _host = new Panel();
            _placeholder = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 13f),
                Visible = false
            };
            _host.Controls.Add(_placeholder);

            Controls.Add(_tabBar);
            Controls.Add(_toolbar);
            Controls.Add(_favBar);
            Controls.Add(_host);
        }

        private Button TombolToolbar(string teks, int x, string tooltip)
        {
            var b = new TombolBulat
            {
                Text = teks,
                Location = new Point(x, 6),
                Size = new Size(34, 34),
                Radius = 17,
                TanpaLatar = true,
                Font = new Font("Segoe UI", 11f)
            };
            _tip.SetToolTip(b, tooltip);
            return b;
        }

        // ================= layout =================

        private void LayoutUlang()
        {
            if (_sidebar == null) return;
            int lebarKanan = Math.Max(0, ClientSize.Width - _lebarSidebar);

            if (_layarPenuh || _modeFokus)
            {
                _sidebar.Visible = false;
                _tabBar.Visible = false;
                _toolbar.Visible = false;
                _favBar.Visible = false;
                _host.Location = new Point(0, 0);
                _host.Size = ClientSize;
                return;
            }
            _sidebar.Visible = true;
            _tabBar.Visible = true;
            _toolbar.Visible = true;
            _favBar.Visible = true;

            _sidebar.Location = new Point(0, 0);
            _sidebar.Size = new Size(_lebarSidebar, ClientSize.Height);

            _tabBar.Location = new Point(_lebarSidebar, 0);
            _tabBar.Size = new Size(lebarKanan, TinggiTabBar);
            _tabFlow.Size = new Size(Math.Max(0, lebarKanan - 46), TinggiTabBar - 4);
            _btnTabBaru.Location = new Point(Math.Max(0, lebarKanan - 40), 3);

            _toolbar.Location = new Point(_lebarSidebar, TinggiTabBar);
            _toolbar.Size = new Size(lebarKanan, TinggiToolbar);
            int xKanan = lebarKanan - 8;
            xKanan -= 34; _btnFokus.Location = new Point(xKanan, 6); xKanan -= 4;
            xKanan -= 34; _btnScreenshot.Location = new Point(xKanan, 6); xKanan -= 4;
            xKanan -= 34; _btnBintang.Location = new Point(xKanan, 6); xKanan -= 6;
            int lebarIp = 210;
            xKanan -= lebarIp;
            _labelIp.SetBounds(xKanan, 8, lebarIp, 30);
            _kotakAlamat.Width = Math.Max(80, xKanan - 140);
            _alamat.Width = Math.Max(48, _kotakAlamat.Width - 32);

            _favBar.Location = new Point(_lebarSidebar, TinggiTabBar + TinggiToolbar);
            _favBar.Size = new Size(lebarKanan, TinggiFavBar);
            _favFlow.Size = new Size(Math.Max(0, lebarKanan - 12), TinggiFavBar - 4);

            int yHost = TinggiTabBar + TinggiToolbar + TinggiFavBar;
            _host.Location = new Point(_lebarSidebar, yHost);
            _host.Size = new Size(lebarKanan, Math.Max(0, ClientSize.Height - yHost));

            // isi sidebar
            _logo.Location = _modeSempit ? new Point(2, 10) : new Point(14, 10);
            _judul.Location = new Point(74, 18);
            _judul.Size = new Size(150, 34);
            _judul.Visible = !_modeSempit;
            _sub.Visible = false;
            _btnPengaturan.Location = new Point(LebarPenuh - 96, 14);
            _btnPengaturan.Size = new Size(42, 34);
            _btnPengaturan.Visible = !_modeSempit;
            _btnPin.Location = new Point(LebarPenuh - 52, 14);
            _btnPin.Visible = !_modeSempit;

            _daftar.Location = new Point(8, 78);
            _daftar.Size = new Size(Math.Max(0, _lebarSidebar - 16),
                                    Math.Max(0, ClientSize.Height - 78 - 122));

            _ringkasan.Location = new Point(14, ClientSize.Height - 114);
            _ringkasan.Size = new Size(LebarPenuh - 28, 20);
            _ringkasan.Visible = !_modeSempit;
            _jamSidebar.Location = new Point(14, ClientSize.Height - 94);
            _jamSidebar.Size = new Size(LebarPenuh - 28, 20);
            _jamSidebar.Visible = !_modeSempit;

            if (_modeSempit)
            {
                _btnTambah.Text = "+";
                _btnTambah.Location = new Point(8, ClientSize.Height - 60);
                _btnTambah.Size = new Size(40, 46);
            }
            else
            {
                _btnTambah.Text = "+ Tambah Chrome";
                _btnTambah.Location = new Point(14, ClientSize.Height - 64);
                _btnTambah.Size = new Size(LebarPenuh - 28, 46);
            }

            TerapkanTemaKeKontrol();
        }

        private void TerapkanTemaKeKontrol()
        {
            if (_sidebar == null) return;
            _sidebar.Palet = _palet;
            _sidebar.Invalidate();
            _judul.ForeColor = _palet.Teks;
            _judul.BackColor = WarnaSidebar();
            _sub.ForeColor = _palet.TeksRedup;
            _ringkasan.ForeColor = _palet.TeksRedup;
            _jamSidebar.ForeColor = _palet.TeksMati;
            _btnTambah.BackColor = _palet.Aksen;
            _btnTambah.ForeColor = Color.White;
            ((TombolBulat)_btnTambah).WarnaHover = _palet.AksenHover;
            _sidebar.BackColor = WarnaSidebar();
            _daftar.BackColor = WarnaSidebar();
            _sub.BackColor = WarnaSidebar();
            _ringkasan.BackColor = WarnaSidebar();
            _jamSidebar.BackColor = WarnaSidebar();
            foreach (var b in new[] { _btnPin, _btnPengaturan })
            {
                b.BackColor = Color.Transparent;
                b.ForeColor = _palet.TeksRedup;
                ((TombolBulat)b).LatarBelakang = WarnaSidebar();
            }
            ((TombolBulat)_btnTambah).LatarBelakang = WarnaSidebar();
            _btnPin.ForeColor = _terkunci ? Color.FromArgb(255, 193, 7) : _palet.TeksRedup;
            _garisSisip.BackColor = _palet.Aksen;

            _tabBar.BackColor = _palet.TabBar;
            _btnTabBaru.BackColor = Color.Transparent;
            _btnTabBaru.ForeColor = _palet.Teks;
            ((TombolBulat)_btnTabBaru).LatarBelakang = _palet.TabBar;

            _toolbar.BackColor = _palet.Toolbar;
            _favBar.BackColor = _palet.Toolbar;
            _host.BackColor = _palet.Gelap ? Color.FromArgb(22, 27, 38) : Color.White;
            _placeholder.BackColor = _host.BackColor;
            _placeholder.ForeColor = _palet.TeksRedup;
            _kotakAlamat.Palet = _palet;
            _kotakAlamat.LatarBelakang = _palet.Toolbar;

            _kotakAlamat.Invalidate();
            _alamat.BackColor = _palet.KotakAlamat;
            _alamat.ForeColor = _palet.KotakAlamatTeks;
            _labelIp.ForeColor = _palet.TeksRedup;
            foreach (var b in new[] { _btnKembali, _btnMaju, _btnMuatUlang, _btnBintang, _btnScreenshot, _btnFokus })
            {
                b.BackColor = Color.Transparent;
                b.ForeColor = _palet.Teks;
                ((TombolBulat)b).LatarBelakang = _palet.Toolbar;
            }
            BackColor = _palet.TabBar;
        }

        // ================= sidebar auto-mengecil =================

        private void AturMode(bool sempit)
        {
            if (_modeSempit == sempit) return;
            _modeSempit = sempit;
            BangunDaftar();
            LayoutUlang();
        }

        private void Lebarkan()
        {
            if (_targetLebar == LebarPenuh) return;
            _targetLebar = LebarPenuh;
            AturMode(false);
            _timerAnim.Start();
        }

        private void Sempitkan()
        {
            if (_targetLebar == LebarSempit) return;
            _targetLebar = LebarSempit;
            _timerAnim.Start();
        }

        private void TimerAnimTick(object sender, EventArgs e)
        {
            int sisa = _targetLebar - _lebarSidebar;
            int langkah = Math.Max(6, Math.Abs(sisa) / 4);
            if (sisa > 0) _lebarSidebar = Math.Min(_targetLebar, _lebarSidebar + langkah);
            else if (sisa < 0) _lebarSidebar = Math.Max(_targetLebar, _lebarSidebar - langkah);

            if (_targetLebar == LebarSempit && _lebarSidebar <= 250)
                AturMode(true);

            LayoutUlang();
            if (_lebarSidebar == _targetLebar) _timerAnim.Stop();
        }

        private void TimerHoverTick(object sender, EventArgs e)
        {
            if (_terkunci || _layarPenuh || _modeFokus || _dragging) return;
            var rect = _sidebar.RectangleToScreen(_sidebar.ClientRectangle);
            if (rect.Contains(Cursor.Position))
            {
                _tickDiLuar = 0;
                Lebarkan();
            }
            else
            {
                _tickDiLuar++;
                if (_tickDiLuar >= 5) Sempitkan();
            }
        }

        // ================= daftar akun + grup =================

        private List<string> DaftarGrup()
        {
            var hasil = new List<string>();
            foreach (var a in _akun)
                if (!hasil.Contains(a.Data.Grup)) hasil.Add(a.Data.Grup);
            return hasil;
        }

        private void BangunDaftar()
        {
            _daftar.SuspendLayout();
            while (_daftar.Controls.Count > 0)
            {
                var c = _daftar.Controls[0];
                _daftar.Controls.RemoveAt(0);
                c.Dispose();
            }
            foreach (var a in _akun) a.Baris = null;

            if (_modeSempit)
            {
                foreach (var a in _akun) TambahBaris(a);
            }
            else
            {
                foreach (var grup in DaftarGrup())
                {
                    var anggota = _akun.Where(a => a.Data.Grup == grup).ToList();
                    bool terlipat = _p.GrupTerlipat.Contains(grup);
                    var kepala = new KepalaGrup
                    {
                        LatarSidebar = WarnaSidebar(),
                        NamaGrup = grup,
                        Jumlah = anggota.Count,
                        Terlipat = terlipat,
                        Palet = _palet,
                        Skala = Skala,
                        Size = new Size(332, 26),
                        Margin = new Padding(0, 10, 0, 4)
                    };
                    string g = grup;
                    kepala.Click += (s, e) =>
                    {
                        if (_p.GrupTerlipat.Contains(g)) _p.GrupTerlipat.Remove(g);
                        else _p.GrupTerlipat.Add(g);
                        JadwalkanSimpan();
                        BangunDaftar();
                    };
                    _daftar.Controls.Add(kepala);
                    if (!terlipat)
                        foreach (var a in anggota) TambahBaris(a);
                }
            }
            _daftar.ResumeLayout();
            PerbaruiSemua();
        }

        private void TambahBaris(AkunRuntime a)
        {
            var baris = new BarisAkun
            {
                LatarSidebar = WarnaSidebar(),
                Data = a.Data,
                ModeSempit = _modeSempit,
                Palet = _palet,
                Skala = Skala,
                Size = _modeSempit ? new Size(44, 52) : new Size(332, 56),
                Margin = new Padding(0, 0, 0, 3)
            };
            a.Baris = baris;
            try
            {
                string fileFoto = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id, "foto.png");
                if (File.Exists(fileFoto))
                    using (var img = Image.FromFile(fileFoto))
                        baris.FotoProfil = new Bitmap(img);
            }
            catch { /* abaikan */ }
            baris.KlikUbah += (s, e) => GantiNama(a);
            baris.KlikOff += (s, e) => MatikanAkun(a);
            baris.KlikHapus += (s, e) => HapusAkun(a);
            baris.KlikVpn += (s, e) => MenuVpn(a, baris);
            baris.MouseDown += (s, e) => BarisMouseDown(a, baris, e);
            baris.MouseMove += (s, e) => BarisMouseMove(a, baris, e);
            baris.MouseUp += (s, e) => BarisMouseUp(a, baris, e);
            baris.AturTooltip(_tip);
            _daftar.Controls.Add(baris);
        }

        private void PerbaruiSemua()
        {
            for (int i = 0; i < _akun.Count; i++)
            {
                var a = _akun[i];
                if (a.Baris == null) continue;
                a.Baris.Menyala = a.Menyala;
                a.Baris.Aktif = (i == _aktif);
                a.Baris.NegaraVpn = !string.IsNullOrEmpty(a.Negara)
                    ? a.Negara
                    : a.Data.ModeVpn == "warp" ? "WARP"
                    : a.Data.ModeVpn == "proton"
                        ? "Proton " + Bantu.NamaNegaraDariKode(a.Data.NegaraVpn)
                    : Bantu.NamaNegaraDariKode(a.Data.NegaraVpn);
                a.Baris.Palet = _palet;
                a.Baris.Skala = Skala;
                a.Baris.Segarkan();
            }
            TulisRingkasan();
        }


        private void TulisRingkasan()
        {
            int menyala = _akun.Count(a => a.Menyala);
            int vpn = _akun.Count(a => a.Data.Vpn && a.Menyala);
            _ringkasan.Text = _akun.Count + " akun • " + menyala + " menyala" +
                              (vpn > 0 ? " • " + vpn + " VPN" : "") +
                              " • online " + FormatDurasi(_p.DetikOnline);
        }

        private static string FormatDurasi(long detik)
        {
            if (detik < 60) return detik + " dtk";
            if (detik < 3600) return (detik / 60) + " mnt";
            return (detik / 3600) + " jam " + ((detik % 3600) / 60) + " mnt";
        }

        private void TimerDetikTick(object sender, EventArgs e)
        {
            var sekarang = DateTime.Now;
            string hariIni = sekarang.ToString("yyyy-MM-dd");
            if (_p.TanggalStatistik != hariIni)
            {
                _p.TanggalStatistik = hariIni;
                _p.DetikOnline = 0;
            }
            _p.DetikOnline++;
            _jamSidebar.Text = "🕐 " + sekarang.ToString("HH:mm:ss") + "  •  " +
                sekarang.ToString("dddd, d MMM yyyy", new System.Globalization.CultureInfo("id-ID"));
            if (_p.DetikOnline % 30 == 0)
            {
                TulisRingkasan();
                JadwalkanSimpan();
            }
        }

        // ---- notifikasi kecil + suara klik + animasi pindah akun ----

        internal void TampilkanToast(string teks, Action aksiKlik = null)
        {
            try
            {
                if (_toast != null && !_toast.IsDisposed) _toast.Close();
                _toast = new FormToast(teks, _palet) { AksiKlik = aksiKlik };
                _toast.TampilkanDi(Screen.FromControl(this).WorkingArea);
            }
            catch { /* abaikan */ }
        }

        private static byte[] _wavKlik;
        internal void BunyiKlik()
        {
            if (!_p.SuaraKlik) return;
            try
            {
                if (_wavKlik == null)
                {
                    int rate = 22050, n = rate * 45 / 1000;
                    using (var ms = new MemoryStream())
                    using (var bw = new BinaryWriter(ms))
                    {
                        bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + n * 2);
                        bw.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                        bw.Write(16); bw.Write((short)1); bw.Write((short)1);
                        bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
                        bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(n * 2);
                        for (int i = 0; i < n; i++)
                        {
                            double t = (double)i / rate;
                            double freq = 880 - 300 * i / n;
                            double amp = 0.32 * Math.Exp(-t * 90);
                            bw.Write((short)(Math.Sin(2 * Math.PI * freq * t) * amp * short.MaxValue));
                        }
                        _wavKlik = ms.ToArray();
                    }
                }
                using (var player = new SoundPlayer(new MemoryStream(_wavKlik)))
                    player.Play();
            }
            catch { /* abaikan */ }
        }

        internal void AnimasiPindahAkun()
        {
            try
            {
                if (_tirai != null && !_tirai.IsDisposed) _tirai.Close();
                var area = _host.RectangleToScreen(_host.ClientRectangle);
                _tirai = new Form
                {
                    FormBorderStyle = FormBorderStyle.None,
                    ShowInTaskbar = false,
                    StartPosition = FormStartPosition.Manual,
                    Bounds = area,
                    BackColor = _palet.Toolbar,
                    Opacity = 0.42
                };
                _tirai.Show(this);
                var timer = new Timer { Interval = 16 };
                timer.Tick += (s2, e2) =>
                {
                    if (_tirai == null || _tirai.IsDisposed) { timer.Stop(); return; }
                    _tirai.Opacity -= 0.07;
                    if (_tirai.Opacity <= 0.02) { timer.Stop(); _tirai.Close(); _tirai = null; }
                };
                timer.Start();
            }
            catch { /* abaikan */ }
        }

        internal void AturModeFokus(bool fokus)
        {
            if (_modeFokus == fokus) return;
            _modeFokus = fokus;
            LayoutUlang();
            if (fokus) TampilkanToast("🎬 Mode fokus — tekan Esc untuk keluar");
        }

        // ---- drag urutan ----
        private void BarisMouseDown(AkunRuntime a, BarisAkun baris, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                TampilkanMenuAkun(a, baris, e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            _dragAkun = a;
            _dragMulai = Cursor.Position;
            _dragging = false;
        }

        private void BarisMouseMove(AkunRuntime a, BarisAkun baris, MouseEventArgs e)
        {
            if (_dragAkun != a || e.Button != MouseButtons.Left || _modeSempit) return;
            if (!_dragging && Math.Abs(Cursor.Position.Y - _dragMulai.Y) > 7)
                _dragging = true;
            if (!_dragging) return;

            var posSidebar = _sidebar.PointToClient(Cursor.Position);
            int ySisip = HitungYSisip(posSidebar.Y);
            _garisSisip.SetBounds(10, ySisip, LebarPenuh - 36, 3);
            _garisSisip.Visible = true;
            _garisSisip.BringToFront();
        }

        private void BarisMouseUp(AkunRuntime a, BarisAkun baris, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            bool tadiDrag = _dragging && _dragAkun == a;
            _garisSisip.Visible = false;
            _dragging = false;
            _dragAkun = null;

            if (tadiDrag)
            {
                var posSidebar = _sidebar.PointToClient(Cursor.Position);
                PindahAkunKePosisi(a, posSidebar.Y);
            }
            else
            {
                int idx = _akun.IndexOf(a);
                if (idx >= 0) PilihAkun(idx);
            }
        }

        // Baris-baris yang sedang tampil, urut dari atas.
        private List<BarisAkun> BarisTampil()
        {
            var hasil = new List<BarisAkun>();
            foreach (Control c in _daftar.Controls)
                if (c is BarisAkun b) hasil.Add(b);
            return hasil;
        }

        private int YTengahBaris(BarisAkun b)
        {
            return _daftar.Top + b.Top + b.Height / 2;
        }

        private int HitungYSisip(int yMouse)
        {
            foreach (var b in BarisTampil())
            {
                if (yMouse < YTengahBaris(b))
                    return _daftar.Top + b.Top - 4;
            }
            var tampil = BarisTampil();
            if (tampil.Count == 0) return _daftar.Top;
            var terakhir = tampil[tampil.Count - 1];
            return _daftar.Top + terakhir.Top + terakhir.Height + 2;
        }

        private void PindahAkunKePosisi(AkunRuntime a, int yMouse)
        {
            AkunRuntime sebelum = null;
            foreach (var b in BarisTampil())
            {
                if (yMouse < YTengahBaris(b))
                {
                    sebelum = _akun.FirstOrDefault(x => x.Baris == b);
                    break;
                }
            }
            if (sebelum == a) return;

            _akun.Remove(a);
            if (sebelum == null)
            {
                a.Data.Grup = _akun.Count > 0 ? _akun[_akun.Count - 1].Data.Grup : a.Data.Grup;
                _akun.Add(a);
            }
            else
            {
                a.Data.Grup = sebelum.Data.Grup;
                _akun.Insert(_akun.IndexOf(sebelum), a);
            }
            _p.Akun = _akun.Select(x => x.Data).ToList();
            _aktif = _akun.IndexOf(AkunAktif() ?? a);
            JadwalkanSimpan();
            BangunDaftar();
        }

        // ---- menu klik kanan ----
        private void TampilkanMenuAkun(AkunRuntime a, Control sumber, Point lokasi)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Ganti nama…", null, (s, e) => GantiNama(a));

            var menuGrup = new ToolStripMenuItem("Pindah ke grup");
            foreach (var g in DaftarGrup())
            {
                string grup = g;
                var item = new ToolStripMenuItem(grup) { Checked = a.Data.Grup == grup };
                item.Click += (s, e) =>
                {
                    a.Data.Grup = grup;
                    JadwalkanSimpan();
                    BangunDaftar();
                };
                menuGrup.DropDownItems.Add(item);
            }
            menuGrup.DropDownItems.Add(new ToolStripSeparator());
            menuGrup.DropDownItems.Add("Grup baru…", null, (s, e) =>
            {
                string nama = TanyaTeks("Grup Baru", "Nama grup baru:", "");
                if (!string.IsNullOrWhiteSpace(nama))
                {
                    a.Data.Grup = nama.Trim();
                    JadwalkanSimpan();
                    BangunDaftar();
                }
            });
            menu.Items.Add(menuGrup);

            var menuWarna = new ToolStripMenuItem("Warna akun");
            string[][] warnaPilihan =
            {
                new[] { "", "Ikut aksen aplikasi" }, new[] { "hijau", "Hijau" },
                new[] { "biru", "Biru" }, new[] { "ungu", "Ungu" },
                new[] { "oranye", "Oranye" }, new[] { "merah", "Merah" },
                new[] { "cyan", "Cyan" }, new[] { "pink", "Pink" },
                new[] { "kuning", "Kuning" }
            };
            foreach (var w in warnaPilihan)
            {
                string kodeWarna = w[0];
                var itemW = new ToolStripMenuItem(w[1])
                {
                    Checked = string.Equals(a.Data.Warna ?? "", kodeWarna, StringComparison.OrdinalIgnoreCase)
                };
                if (kodeWarna.Length > 0)
                {
                    var bmp = new Bitmap(14, 14);
                    using (var g = Graphics.FromImage(bmp))
                    using (var brush = new SolidBrush(Palet.WarnaAksen(kodeWarna)))
                        g.FillEllipse(brush, 1, 1, 12, 12);
                    itemW.Image = bmp;
                }
                itemW.Click += (s2, e2) =>
                {
                    a.Data.Warna = kodeWarna.Length == 0 ? null : kodeWarna;
                    JadwalkanSimpan();
                    PerbaruiSemua();
                };
                menuWarna.DropDownItems.Add(itemW);
            }
            menu.Items.Add(menuWarna);
            menu.Items.Add("Ganti foto profil…", null, (s2, e2) => GantiFotoProfil(a));
            string fileFotoAkun = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id, "foto.png");
            if (File.Exists(fileFotoAkun))
                menu.Items.Add("Hapus foto profil", null, (s2, e2) =>
                {
                    try { File.Delete(fileFotoAkun); } catch { }
                    BangunDaftar();
                });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("VPN: pilih negara…", null,
                (s, e) => MenuVpn(a, sumber));
            var menuBersih = new ToolStripMenuItem("🧹 Bersihkan data akun ini");
            menuBersih.DropDownItems.Add("Cache saja (login tetap aman)", null,
                (s, e) => BersihkanData(a, "cache"));
            menuBersih.DropDownItems.Add("History & unduhan", null,
                (s, e) => BersihkanData(a, "history"));
            menuBersih.DropDownItems.Add("Cookies & data situs (akan logout)", null,
                (s, e) => BersihkanData(a, "cookies"));
            menuBersih.DropDownItems.Add(new ToolStripSeparator());
            menuBersih.DropDownItems.Add("Semua data (seperti browser baru)", null,
                (s, e) => BersihkanData(a, "semua"));
            menu.Items.Add(menuBersih);
            if (a.Menyala)
                menu.Items.Add("Off (tutup browser akun ini)", null, (s, e) => MatikanAkun(a));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Hapus akun…", null, (s, e) => HapusAkun(a));
            menu.Show(sumber, lokasi);
        }

        // Bersihkan data akun ini saja, sesuai pilihan: cache / history / cookies / semua.
        private async void BersihkanData(AkunRuntime a, string pilihan)
        {
            string label = pilihan == "cache" ? "Cache"
                : pilihan == "history" ? "History"
                : pilihan == "cookies" ? "Cookies & data situs"
                : "Semua data";
            if (pilihan == "cookies" || pilihan == "semua")
            {
                var jawab = MessageBox.Show(this,
                    label + " akun \"" + a.Data.Nama + "\" akan dihapus.\r\n\r\n" +
                    "Akun ini akan LOGOUT dari semua situs dan harus login ulang. Lanjut?",
                    "Bersihkan Data", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (jawab != DialogResult.Yes) return;
            }
            try
            {
                var tabSiap = a.Tabs.FirstOrDefault(t => t.Siap && t.View != null
                    && t.View.CoreWebView2 != null);
                if (a.Menyala && tabSiap != null)
                {
                    CoreWebView2BrowsingDataKinds jenis;
                    if (pilihan == "cache")
                        jenis = CoreWebView2BrowsingDataKinds.DiskCache
                            | CoreWebView2BrowsingDataKinds.CacheStorage
                            | CoreWebView2BrowsingDataKinds.ServiceWorkers
                            | CoreWebView2BrowsingDataKinds.FileSystems;
                    else if (pilihan == "history")
                        jenis = CoreWebView2BrowsingDataKinds.BrowsingHistory
                            | CoreWebView2BrowsingDataKinds.DownloadHistory;
                    else if (pilihan == "cookies")
                        jenis = CoreWebView2BrowsingDataKinds.Cookies
                            | CoreWebView2BrowsingDataKinds.AllDomStorage
                            | CoreWebView2BrowsingDataKinds.CacheStorage
                            | CoreWebView2BrowsingDataKinds.ServiceWorkers;
                    else
                        jenis = CoreWebView2BrowsingDataKinds.AllProfile;
                    await tabSiap.View.CoreWebView2.Profile.ClearBrowsingDataAsync(jenis);
                }
                else if (pilihan == "cache")
                {
                    // Akun sedang Off: hapus folder cache-nya langsung.
                    string profil = Path.Combine(Penyimpanan.ProfilRoot,
                        "Chrome" + a.Data.Id, "EBWebView", "Default");
                    foreach (string sub in new[]
                    {
                        "Cache", "Code Cache", "GPUCache", "Service Worker",
                        Path.Combine("Storage", "ext")
                    })
                    {
                        string dir = Path.Combine(profil, sub);
                        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
                        catch { }
                    }
                }
                else
                {
                    TampilkanToast("Nyalakan dulu akun " + a.Data.Nama
                        + " untuk membersihkan " + label.ToLower());
                    return;
                }
                TampilkanToast("🧹 " + label + " " + a.Data.Nama + " sudah dibersihkan");
            }
            catch (Exception ex)
            {
                TampilkanToast("Gagal membersihkan: " + ex.Message);
            }
        }

        private void GantiFotoProfil(AkunRuntime a)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Pilih foto profil untuk " + a.Data.Nama;
                dlg.Filter = "Gambar|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string folder = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id);
                    Directory.CreateDirectory(folder);
                    using (var img = Image.FromFile(dlg.FileName))
                    {
                        int sisi = Math.Min(img.Width, img.Height);
                        var potong = new Rectangle((img.Width - sisi) / 2, (img.Height - sisi) / 2, sisi, sisi);
                        using (var hasil = new Bitmap(160, 160))
                        using (var g = Graphics.FromImage(hasil))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(img, new Rectangle(0, 0, 160, 160), potong, GraphicsUnit.Pixel);
                            hasil.Save(Path.Combine(folder, "foto.png"),
                                System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                    BangunDaftar();
                    TampilkanToast("📷 Foto profil " + a.Data.Nama + " terpasang");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Gagal memasang foto: " + ex.Message,
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // ================= aksi akun =================

        private AkunRuntime AkunAktif()
        {
            return (_aktif >= 0 && _aktif < _akun.Count) ? _akun[_aktif] : null;
        }

        private TabRuntime TabAktifRuntime()
        {
            var a = AkunAktif();
            if (a == null || a.Tabs.Count == 0) return null;
            int i = Math.Min(Math.Max(0, a.TabAktif), a.Tabs.Count - 1);
            return a.Tabs[i];
        }

        private void TambahAkun()
        {
            int maxId = _akun.Count == 0 ? 0 : _akun.Max(a => a.Data.Id);
            var data = new AkunData { Id = maxId + 1, Nama = "Chrome " + (maxId + 1), Grup = "Umum" };
            var a = new AkunRuntime { Data = data };
            _akun.Add(a);
            _p.Akun = _akun.Select(x => x.Data).ToList();
            JadwalkanSimpan();
            BangunDaftar();
            PilihAkun(_akun.Count - 1);
        }

        private void GantiNama(AkunRuntime a)
        {
            string baru = TanyaTeks("Ganti Nama", "Nama baru untuk akun ini:", a.Data.Nama);
            if (!string.IsNullOrWhiteSpace(baru))
            {
                a.Data.Nama = baru.Trim().Replace("|", "-");
                JadwalkanSimpan();
                BangunDaftar();
            }
        }

        private async void HapusAkun(AkunRuntime a)
        {
            var jawab = MessageBox.Show(this,
                "Hapus akun \"" + a.Data.Nama + "\"?\r\n\r\n" +
                "Barisnya hilang dari daftar dan login yang tersimpan " +
                "untuk akun ini ikut terhapus. Tidak bisa dikembalikan.",
                "Hapus Akun", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (jawab != DialogResult.Yes) return;

            bool yangAktif = (AkunAktif() == a);
            HentikanTunnel(a);
            TutupSemuaTab(a);
            _akun.Remove(a);
            _p.Akun = _akun.Select(x => x.Data).ToList();
            if (yangAktif) _aktif = -1;
            else if (_aktif >= _akun.Count) _aktif = _akun.Count - 1;

            JadwalkanSimpan();
            BangunDaftar();
            BangunTabBar();
            if (yangAktif)
            {
                _alamat.Text = "";
                _labelIp.Text = "IP: —";
                TampilkanPlaceholder(_akun.Count == 0
                    ? "Belum ada akun.\r\nKlik \"+ Tambah Chrome\" di daftar kiri untuk menambah."
                    : "Akun tadi sudah dihapus.\r\nKlik akun lain di daftar kiri untuk membuka browsernya.");
            }

            string folderProfil = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id);
            bool terhapus = false;
            for (int coba = 0; coba < 15 && !terhapus; coba++)
            {
                try
                {
                    if (Directory.Exists(folderProfil))
                        Directory.Delete(folderProfil, true);
                    terhapus = true;
                }
                catch { await Task.Delay(400); }
            }
            if (!terhapus)
            {
                MessageBox.Show(this,
                    "Akun \"" + a.Data.Nama + "\" sudah hilang dari daftar, tapi folder " +
                    "loginnya masih terkunci sesaat.\r\n\r\n" +
                    "Tutup aplikasi ini lalu hapus manual folder:\r\n" + folderProfil,
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void TampilkanPlaceholder(string teks)
        {
            _placeholder.Text = teks;
            _placeholder.Visible = true;
            _placeholder.BringToFront();
        }

        // ================= favorit =================

        private void BangunFavorit()
        {
            _favFlow.SuspendLayout();
            while (_favFlow.Controls.Count > 0)
            {
                var c = _favFlow.Controls[0];
                _favFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            foreach (var f in _p.Favorit)
            {
                var fav = f;
                var b = new TombolBulat
                {
                    Text = fav.Nama,
                    AutoSize = true,
                    Height = 28,
                    Radius = 14,
                    RataKiri = true,
                    TanpaLatar = true,
                    Font = new Font("Segoe UI", 9.5f),
                    Margin = new Padding(0, 0, 6, 0),
                    Padding = new Padding(6, 0, 12, 0),
                    BackColor = Color.Transparent,
                    LatarBelakang = _palet.Toolbar,
                    ForeColor = _palet.Teks
                };
                b.MouseEnter += (s2, e2) => b.Padding = new Padding(8, 0, 14, 0);
                b.MouseLeave += (s2, e2) => b.Padding = new Padding(6, 0, 12, 0);
                b.Click += (s, e) => BukaFavorit(fav.Url);
                b.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        var menu = new ContextMenuStrip();
                        menu.Items.Add("Hapus dari favorit", null, (s2, e2) =>
                        {
                            _p.Favorit.Remove(fav);
                            JadwalkanSimpan();
                            BangunFavorit();
                            HalamanAwal.Tulis(_p, _palet);
                        });
                        menu.Show(b, e.Location);
                    }
                };
                _favFlow.Controls.Add(b);
                MuatFaviconTombolAsync(b, fav.Url);
            }
            _favFlow.ResumeLayout();
        }

        private async void MuatFaviconTombolAsync(Button tombol, string url)
        {
            try
            {
                string domain = new Uri(url).Host;
                Image img;
                if (!_cacheFavicon.TryGetValue(domain, out img))
                {
                    var bytes = await HttpLangsung.GetByteArrayAsync(
                        "https://www.google.com/s2/favicons?domain=" + domain + "&sz=32");
                    using (var ms = new MemoryStream(bytes))
                        img = new Bitmap(Image.FromStream(ms), new Size(16, 16));
                    _cacheFavicon[domain] = img;
                }
                if (!tombol.IsDisposed) tombol.Image = img;
            }
            catch { /* abaikan */ }
        }

        private void BukaFavorit(string url)
        {
            var a = AkunAktif();
            if (a == null)
            {
                if (_akun.Count == 0) return;
                PilihAkun(0);
                a = AkunAktif();
            }
            if (!a.Menyala)
            {
                NyalakanAkunAsync(a, url);
                return;
            }
            var t = TabAktifRuntime();
            if (t != null && t.Siap) t.View.CoreWebView2.Navigate(url);
        }

        private void TambahFavoritDariHalaman()
        {
            var t = TabAktifRuntime();
            if (t == null || !t.Siap || t.View.Source == null) return;
            string url = t.View.Source.ToString();
            if (HalamanAwal.ApakahHalamanAwal(url) ||
                !(url.StartsWith("http://") || url.StartsWith("https://")))
            {
                MessageBox.Show(this, "Halaman ini tidak bisa disimpan ke favorit.",
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_p.Favorit.Any(f => f.Url == url))
            {
                MessageBox.Show(this, "Halaman ini sudah ada di favorit.",
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string nama = t.Judul;
            if (string.IsNullOrWhiteSpace(nama) || nama == "Tab baru")
            {
                try { nama = new Uri(url).Host; } catch { nama = url; }
            }
            if (nama.Length > 24) nama = nama.Substring(0, 24);
            _p.Favorit.Add(new Favorit { Nama = nama, Url = url });
            JadwalkanSimpan();
            BangunFavorit();
            HalamanAwal.Tulis(_p, _palet);
        }

        // ================= pengaturan =================

        private void BukaPengaturan()
        {
            using (var dlg = new DialogPengaturan(_p, _palet))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    Text = string.IsNullOrWhiteSpace(_p.NamaAplikasi) ? "Multi Chrome" : _p.NamaAplikasi;
                    _palet = Palet.Ambil(_p.Tema, _p.Aksen);
                    HalamanAwal.Tulis(_p, _palet);
                    BangunDaftar();
                    BangunFavorit();
                    BangunTabBar();
                    LayoutUlang();
                    TerapkanSkemaWarnaSemua();
                    JadwalkanSimpan();
                }
            }
        }

        private void TerapkanSkemaWarnaSemua()
        {
            foreach (var a in _akun)
                foreach (var t in a.Tabs)
                    if (t.Siap) TerapkanSkemaWarna(t);
        }

        private void TerapkanSkemaWarna(TabRuntime t)
        {
            try
            {
                t.View.CoreWebView2.Profile.PreferredColorScheme = _palet.Gelap
                    ? CoreWebView2PreferredColorScheme.Dark
                    : CoreWebView2PreferredColorScheme.Light;
            }
            catch { /* abaikan */ }
        }

        // ================= layar penuh =================

        private void FormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                e.Handled = true;
                AturLayarPenuh(!_layarPenuh, false);
            }
            else if (e.KeyCode == Keys.Escape && _layarPenuh)
            {
                e.Handled = true;
                AturLayarPenuh(false, false);
            }
            else if (e.KeyCode == Keys.Escape && _modeFokus)
            {
                e.Handled = true;
                AturModeFokus(false);
            }
        }

        private void AturLayarPenuh(bool penuh, bool dariHalaman)
        {
            if (penuh == _layarPenuh)
            {
                if (penuh) _layarPenuhDariHalaman = dariHalaman;
                return;
            }
            _layarPenuh = penuh;
            _layarPenuhDariHalaman = penuh && dariHalaman;
            if (penuh)
            {
                _stateSebelum = WindowState;
                _boundsSebelum = Bounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = _stateSebelum;
                if (_stateSebelum == FormWindowState.Normal) Bounds = _boundsSebelum;
            }
            LayoutUlang();
        }

        // ================= simpan =================

        private void JadwalkanSimpan()
        {
            _timerSimpan.Stop();
            _timerSimpan.Start();
        }

        private void SimpanSemua()
        {
            foreach (var a in _akun)
            {
                if (a.Menyala && a.Tabs.Count > 0)
                {
                    a.Data.Tabs = a.Tabs
                        .Select(t => t.Url)
                        .Where(u => !string.IsNullOrEmpty(u))
                        .Take(12).ToList();
                    a.Data.TabAktif = Math.Min(a.TabAktif, Math.Max(0, a.Data.Tabs.Count - 1));
                }
            }
            _p.Akun = _akun.Select(x => x.Data).ToList();
            Penyimpanan.Simpan(_p);
        }

        // ================= dialog teks =================

        internal string TanyaTeks(string judul, string label, string awal)
        {
            using (var dlg = new Form())
            {
                dlg.Text = judul;
                dlg.ClientSize = new Size(380, 150);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MinimizeBox = false;
                dlg.MaximizeBox = false;
                dlg.Font = new Font("Segoe UI", 10f);

                var lbl = new Label { Text = label, Location = new Point(16, 14), Size = new Size(348, 22) };
                var edit = new TextBox { Text = awal ?? "", Location = new Point(16, 42), Size = new Size(348, 28) };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(204, 92), Size = new Size(76, 32) };
                var batal = new Button { Text = "Batal", DialogResult = DialogResult.Cancel, Location = new Point(288, 92), Size = new Size(76, 32) };
                dlg.Controls.Add(lbl);
                dlg.Controls.Add(edit);
                dlg.Controls.Add(ok);
                dlg.Controls.Add(batal);
                dlg.AcceptButton = ok;
                dlg.CancelButton = batal;
                edit.SelectAll();
                return dlg.ShowDialog(this) == DialogResult.OK ? edit.Text : null;
            }
        }
    }

    // Dialog pengaturan tampilan.
    internal class DialogPengaturan : Form
    {
        private readonly Pengaturan _p;
        private string _tema, _aksen, _huruf;
        private bool _latar;
        private TextBox _editNama;
        private CheckBox _cekSuara;
        private readonly List<Button> _swatch = new List<Button>();
        private Label _labelLatar;

        public DialogPengaturan(Pengaturan p, Palet palet)
        {
            _p = p;
            _tema = p.Tema;
            _aksen = p.Aksen;
            _huruf = p.Huruf;
            _latar = p.LatarGambar;

            Text = "Pengaturan Tampilan";
            ClientSize = new Size(420, 640);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10f);

            int y = 16;
            TambahLabel("Tema", y); y += 26;
            string temaKini = (_tema ?? "gelap").ToLowerInvariant();
            TambahRadio("Gelap", 16, y, temaKini == "gelap", () => _tema = "gelap");
            TambahRadio("Terang", 110, y, temaKini == "terang", () => _tema = "terang");
            TambahRadio("Midnight", 204, y, temaKini == "midnight",
                () => { _tema = "midnight"; _aksen = "ungu"; SegarkanSwatch(); });
            y += 30;
            TambahRadio("Sunset", 16, y, temaKini == "sunset",
                () => { _tema = "sunset"; _aksen = "oranye"; SegarkanSwatch(); });
            TambahRadio("Ocean", 110, y, temaKini == "ocean",
                () => { _tema = "ocean"; _aksen = "biru"; SegarkanSwatch(); });
            TambahRadio("Sakura", 204, y, temaKini == "sakura",
                () => { _tema = "sakura"; _aksen = "pink"; SegarkanSwatch(); });
            y += 40;

            TambahLabel("Warna aksen", y); y += 28;
            string[] aksenNama = { "hijau", "biru", "ungu", "oranye", "merah", "cyan", "pink", "kuning" };
            for (int i = 0; i < aksenNama.Length; i++)
            {
                string nama = aksenNama[i];
                var b = new Button
                {
                    Size = new Size(40, 36),
                    Location = new Point(16 + i * 47, y),
                    BackColor = Palet.WarnaAksen(nama),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Tag = nama
                };
                b.FlatAppearance.BorderSize = 3;
                b.Click += (s, e) => { _aksen = nama; SegarkanSwatch(); };
                _swatch.Add(b);
                Controls.Add(b);
            }
            SegarkanSwatch();
            y += 52;

            TambahLabel("Ukuran huruf daftar akun", y); y += 26;
            TambahRadio("Kecil", 16, y, _huruf == "kecil", () => _huruf = "kecil");
            TambahRadio("Sedang", 110, y, _huruf != "kecil" && _huruf != "besar", () => _huruf = "sedang");
            TambahRadio("Besar", 220, y, _huruf == "besar", () => _huruf = "besar");
            y += 44;

            TambahLabel("Gambar latar halaman awal", y); y += 28;
            var btnPilih = new Button { Text = "Pilih gambar…", Location = new Point(16, y), Size = new Size(130, 34) };
            btnPilih.Click += (s, e) => PilihGambarLatar();
            Controls.Add(btnPilih);
            var btnHapus = new Button { Text = "Hapus", Location = new Point(154, y), Size = new Size(80, 34) };
            btnHapus.Click += (s, e) =>
            {
                _latar = false;
                try { File.Delete(Path.Combine(Penyimpanan.FolderExe, "latar.jpg")); } catch { }
                SegarkanLabelLatar();
            };
            Controls.Add(btnHapus);
            _labelLatar = new Label { Location = new Point(16, y + 40), Size = new Size(388, 20) };
            Controls.Add(_labelLatar);
            SegarkanLabelLatar();
            y += 84;

            TambahLabel("Nama aplikasi", y); y += 28;
            _editNama = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(_p.NamaAplikasi) ? "Multi Chrome" : _p.NamaAplikasi,
                Location = new Point(16, y),
                Size = new Size(388, 28),
                Font = new Font("Segoe UI", 10.5f)
            };
            Controls.Add(_editNama);
            y += 44;

            _cekSuara = new CheckBox
            {
                Text = "Suara klik halus saat pindah akun / VPN tersambung",
                Checked = _p.SuaraKlik,
                Location = new Point(16, y),
                Size = new Size(388, 26)
            };
            Controls.Add(_cekSuara);
            y += 44;

            var ok = new Button { Text = "Simpan", Location = new Point(232, y), Size = new Size(84, 36) };
            ok.Click += (s, e) =>
            {
                _p.Tema = _tema;
                _p.Aksen = _aksen;
                _p.Huruf = _huruf;
                _p.LatarGambar = _latar;
                _p.NamaAplikasi = string.IsNullOrWhiteSpace(_editNama.Text)
                    ? "Multi Chrome" : _editNama.Text.Trim();
                _p.SuaraKlik = _cekSuara.Checked;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(ok);
            var batal = new Button { Text = "Batal", DialogResult = DialogResult.Cancel, Location = new Point(324, y), Size = new Size(80, 36) };
            Controls.Add(batal);
            AcceptButton = ok;
            CancelButton = batal;
        }

        private void TambahLabel(string teks, int y)
        {
            Controls.Add(new Label
            {
                Text = teks,
                Location = new Point(16, y),
                Size = new Size(388, 22),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            });
        }

        private RadioButton TambahRadio(string teks, int x, int y, bool terpilih, Action aksi)
        {
            var rb = new RadioButton
            {
                Text = teks,
                Location = new Point(x, y),
                Size = new Size(100, 24),
                Checked = terpilih
            };
            rb.CheckedChanged += (s, e) => { if (rb.Checked) aksi(); };
            Controls.Add(rb);
            return rb;
        }

        private void SegarkanSwatch()
        {
            foreach (var b in _swatch)
                b.FlatAppearance.BorderColor = (string)b.Tag == _aksen ? Color.White : Color.FromArgb(120, 130, 145);
        }

        private void SegarkanLabelLatar()
        {
            _labelLatar.Text = _latar ? "Gambar latar terpasang." : "Tidak ada gambar latar (gradasi bawaan).";
        }

        private void PilihGambarLatar()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Pilih gambar latar";
                dlg.Filter = "Gambar|*.jpg;*.jpeg;*.png;*.bmp;*.webp";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (var img = Image.FromFile(dlg.FileName))
                    {
                        img.Save(Path.Combine(Penyimpanan.FolderExe, "latar.jpg"),
                            System.Drawing.Imaging.ImageFormat.Jpeg);
                    }
                    _latar = true;
                    SegarkanLabelLatar();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Gagal memasang gambar: " + ex.Message,
                        "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
