using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MultiChrome
{
    internal partial class FormUtama
    {
        // ================= pilih akun / tab =================

        private void PilihAkun(int idx)
        {
            if (idx < 0 || idx >= _akun.Count) return;
            bool pindah = _aktif != idx && _aktif >= 0 && Visible && Opacity > 0.5;
            _aktif = idx;
            if (pindah)
            {
                BunyiKlik();
                AnimasiPindahAkun();
            }
            var a = _akun[idx];

            foreach (var lain in _akun)
                foreach (var t in lain.Tabs)
                    if (t.View != null) t.View.Visible = (lain == a && lain.Tabs.IndexOf(t) == lain.TabAktif);

            _placeholder.Visible = false;
            PerbaruiSemua();
            BangunTabBar();
            PerbaruiAlamat();
            PerbaruiLabelIp(a);

            if (!a.Menyala && !a.SedangMemuat)
                NyalakanAkunAsync(a, null);
            else if (a.Menyala)
                RefreshIpAsync(a);
        }

        private void PilihTab(AkunRuntime a, int idxTab)
        {
            if (idxTab < 0 || idxTab >= a.Tabs.Count) return;
            a.TabAktif = idxTab;
            for (int i = 0; i < a.Tabs.Count; i++)
                if (a.Tabs[i].View != null)
                    a.Tabs[i].View.Visible = (a == AkunAktif() && i == idxTab);
            BangunTabBar();
            PerbaruiAlamat();
            JadwalkanSimpan();
        }

        private void BangunTabBar()
        {
            _tabFlow.SuspendLayout();
            while (_tabFlow.Controls.Count > 0)
            {
                var c = _tabFlow.Controls[0];
                _tabFlow.Controls.RemoveAt(0);
                c.Dispose();
            }

            var a = AkunAktif();
            if (a != null && a.Tabs.Count > 0)
            {
                for (int i = 0; i < a.Tabs.Count; i++)
                {
                    int idx = i;
                    var tab = a.Tabs[i];
                    var kontrol = new TabKontrol
                    {
                        LatarTabBar = _palet.TabBar,
                        Judul = tab.Judul,
                        Favicon = tab.Favicon,
                        Aktif = idx == a.TabAktif,
                        Palet = _palet,
                        Size = new Size(190, TinggiTabBar - 6),
                        Margin = new Padding(0, 0, 4, 0)
                    };
                    kontrol.KlikTab += (s, e) => PilihTab(a, idx);
                    kontrol.TutupTab += (s, e) => TutupTab(a, idx);
                    _tabFlow.Controls.Add(kontrol);
                }
            }
            _tabFlow.ResumeLayout();
            _btnTabBaru.Enabled = a != null && a.Menyala;
        }

        // ================= nyala / mati akun =================

        private async void NyalakanAkunAsync(AkunRuntime a, string urlPembuka)
        {
            if (a.Menyala || a.SedangMemuat) return;
            a.SedangMemuat = true;
            PerbaruiSemua();
            try
            {
                if (a.Data.Vpn)
                {
                    a.Negara = "menyambung…";
                    PerbaruiSemua();
                    bool siap = await MulaiTunnelAsync(a);
                    if (!siap)
                    {
                        a.Negara = "belum tersambung";
                        TampilkanToast("⚠️ VPN " + a.Data.Nama + " belum tersambung — coba negara lain");
                    }
                    else
                    {
                        BunyiKlik();
                        TampilkanToast("🌐 VPN " +
                            (string.IsNullOrEmpty(a.Negara) ? Bantu.NamaNegaraDariKode(a.Data.NegaraVpn) : a.Negara) +
                            " tersambung — " + a.Data.Nama);
                    }
                    PerbaruiSemua();
                    if (AkunAktif() == a) PerbaruiLabelIp(a);
                }

                a.Env = await BuatEnvironmentAsync(a);

                var urls = new List<string>();
                if (!string.IsNullOrEmpty(urlPembuka)) urls.Add(urlPembuka);
                else if (a.Data.Tabs != null && a.Data.Tabs.Count > 0) urls.AddRange(a.Data.Tabs.Take(12));
                else urls.Add(HalamanAwal.UrlFile);

                foreach (var url in urls)
                    await BuatTabAsync(a, url, false);

                int tabAwal = Math.Min(Math.Max(0, a.Data.TabAktif), a.Tabs.Count - 1);
                a.TabAktif = tabAwal;
                if (AkunAktif() == a)
                {
                    PilihTab(a, tabAwal);
                    RefreshIpAsync(a);
                }
            }
            catch (Exception ex)
            {
                a.Env = null;
                MessageBox.Show(this,
                    "Browser di dalam aplikasi gagal dimuat.\r\n\r\n" +
                    "Kemungkinan mesin browser bawaan Windows (WebView2) belum terpasang " +
                    "di laptop ini. Pasang Microsoft Edge versi terbaru, lalu coba lagi.\r\n\r\n" +
                    "Detail: " + ex.Message,
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                a.SedangMemuat = false;
                PerbaruiSemua();
                BangunTabBar();
            }
        }

        private async Task<CoreWebView2Environment> BuatEnvironmentAsync(AkunRuntime a)
        {
            string folderProfil = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id);
            Directory.CreateDirectory(folderProfil);

            var opsi = new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments = a.Data.Vpn
                    ? "--proxy-server=\"socks5://127.0.0.1:" + PortTunnel(a) + "\""
                    : "--no-proxy-server"
            };

            Exception terakhir = null;
            for (int coba = 0; coba < 6; coba++)
            {
                try
                {
                    return await CoreWebView2Environment.CreateAsync(null, folderProfil, opsi);
                }
                catch (Exception ex)
                {
                    terakhir = ex;
                    await Task.Delay(500);
                }
            }
            throw terakhir;
        }

        private void TutupSemuaTab(AkunRuntime a)
        {
            // Simpan URL tab sebelum ditutup, buat dipulihkan saat dinyalakan lagi.
            if (a.Tabs.Count > 0)
            {
                a.Data.Tabs = a.Tabs.Select(t => t.Url)
                    .Where(u => !string.IsNullOrEmpty(u)).Take(12).ToList();
                a.Data.TabAktif = Math.Min(a.TabAktif, Math.Max(0, a.Data.Tabs.Count - 1));
            }
            foreach (var t in a.Tabs)
            {
                if (t.View != null)
                {
                    _host.Controls.Remove(t.View);
                    t.View.Dispose();
                    t.View = null;
                }
                if (t.Favicon != null) { t.Favicon.Dispose(); t.Favicon = null; }
            }
            a.Tabs.Clear();
            a.Env = null;
            a.Ip = null;
            a.Negara = null;
        }

        private void MatikanAkun(AkunRuntime a)
        {
            if (!a.Menyala) return;
            HentikanTunnel(a);
            TutupSemuaTab(a);
            JadwalkanSimpan();
            if (AkunAktif() == a)
            {
                _alamat.Text = "";
                _labelIp.Text = "IP: —";
                BangunTabBar();
                TampilkanPlaceholder("Browser \"" + a.Data.Nama + "\" sedang Off.\r\n" +
                    "Klik nama akunnya di daftar kiri untuk menyalakan lagi.\r\n" +
                    "Login tetap tersimpan, tidak perlu login ulang.");
            }
            PerbaruiSemua();
        }

        // ================= tab =================

        private async Task<TabRuntime> BuatTabAsync(AkunRuntime a, string url, bool pilih)
        {
            var tab = new TabRuntime { Url = url };
            var view = new WebView2 { Dock = DockStyle.Fill, Visible = false };
            tab.View = view;
            a.Tabs.Add(tab);
            _host.Controls.Add(view);

            await view.EnsureCoreWebView2Async(a.Env);
            tab.Siap = true;
            var core = view.CoreWebView2;

            // Tombol pintasan ditangkap lewat script di halaman.
            try
            {
                await core.AddScriptToExecuteOnDocumentCreatedAsync(
                    "document.addEventListener('keydown',function(e){" +
                    "var k=(e.key||'').toLowerCase();" +
                    "if((e.ctrlKey||e.metaKey)&&(k==='t'||k==='w'||k==='l')){e.preventDefault();chrome.webview.postMessage('pintasan:'+k);}" +
                    "else if(e.ctrlKey&&k==='tab'){e.preventDefault();chrome.webview.postMessage('pintasan:tab');}" +
                    "else if(k==='f11'){e.preventDefault();chrome.webview.postMessage('pintasan:f11');}" +
                    "else if(k==='escape'){chrome.webview.postMessage('pintasan:esc');}" +
                    "},true);");
            }
            catch { /* abaikan */ }
            core.WebMessageReceived += (s, e) =>
            {
                try
                {
                    string pesan = e.TryGetWebMessageAsString();
                    if (pesan != null && pesan.StartsWith("pintasan:"))
                        TanganiTombolPintasan(a, tab, pesan.Substring("pintasan:".Length));
                }
                catch { /* abaikan */ }
            };

            TerapkanSkemaWarna(tab);

            core.DownloadStarting += (s, e) => TanganiUnduhan(e);
            core.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                TabBaru(a, e.Uri, true);
            };
            core.DocumentTitleChanged += (s, e) =>
            {
                string judul = core.DocumentTitle;
                if (HalamanAwal.ApakahHalamanAwal(tab.Url)) judul = "Halaman Awal";
                if (string.IsNullOrWhiteSpace(judul)) judul = "Tab baru";
                if (tab.Judul != judul)
                {
                    tab.Judul = judul;
                    if (AkunAktif() == a) BangunTabBar();
                }
            };
            core.FaviconChanged += async (s, e) =>
            {
                try
                {
                    using (var stream = await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png))
                    {
                        if (stream != null && stream.Length > 0)
                        {
                            var lama = tab.Favicon;
                            tab.Favicon = new Bitmap(Image.FromStream(stream), new Size(16, 16));
                            if (lama != null) lama.Dispose();
                            if (AkunAktif() == a) BangunTabBar();
                        }
                    }
                }
                catch { /* abaikan */ }
            };
            core.ContainsFullScreenElementChanged += (s, e) =>
            {
                if (core.ContainsFullScreenElement) AturLayarPenuh(true, true);
                else if (_layarPenuhDariHalaman) AturLayarPenuh(false, true);
            };
            view.SourceChanged += (s, e) =>
            {
                if (view.Source != null)
                {
                    tab.Url = view.Source.ToString();
                    if (AkunAktif() == a && a.Tabs.IndexOf(tab) == a.TabAktif)
                        PerbaruiAlamat();
                    JadwalkanSimpan();
                }
            };
            core.NavigationCompleted += (s, e) =>
            {
                if (AkunAktif() == a && a.Tabs.IndexOf(tab) == a.TabAktif)
                    PerbaruiAlamat();
            };

            core.Navigate(url);

            if (pilih && AkunAktif() == a)
                PilihTab(a, a.Tabs.Count - 1);
            else if (AkunAktif() == a)
                BangunTabBar();

            return tab;
        }

        private async void TabBaru(AkunRuntime a, string url, bool pilih)
        {
            if (!a.Menyala) return;
            try { await BuatTabAsync(a, url, pilih); }
            catch { /* abaikan */ }
            JadwalkanSimpan();
        }

        private void TutupTab(AkunRuntime a, int idx)
        {
            if (idx < 0 || idx >= a.Tabs.Count) return;
            var tab = a.Tabs[idx];
            a.Tabs.RemoveAt(idx);
            if (tab.View != null)
            {
                _host.Controls.Remove(tab.View);
                tab.View.Dispose();
            }
            if (tab.Favicon != null) tab.Favicon.Dispose();

            if (a.Tabs.Count == 0)
            {
                // Tab terakhir ditutup = akun Off.
                HentikanTunnel(a);
                a.Data.Tabs = new List<string>();
                a.Env = null;
                a.Ip = null;
                a.Negara = null;
                if (AkunAktif() == a)
                {
                    _alamat.Text = "";
                    _labelIp.Text = "IP: —";
                    TampilkanPlaceholder("Browser \"" + a.Data.Nama + "\" sedang Off.\r\n" +
                        "Klik nama akunnya di daftar kiri untuk menyalakan lagi.");
                }
            }
            else
            {
                if (a.TabAktif >= a.Tabs.Count) a.TabAktif = a.Tabs.Count - 1;
                else if (idx < a.TabAktif) a.TabAktif--;
                if (AkunAktif() == a) PilihTab(a, a.TabAktif);
            }
            JadwalkanSimpan();
            BangunTabBar();
            PerbaruiSemua();
        }

        private void TanganiTombolPintasan(AkunRuntime a, TabRuntime tab, string aksi)
        {
            switch (aksi)
            {
                case "t":
                    TabBaru(a, HalamanAwal.UrlFile, true);
                    break;
                case "w":
                    TutupTab(a, a.Tabs.IndexOf(tab));
                    break;
                case "tab":
                    if (a.Tabs.Count > 1)
                        PilihTab(a, (a.TabAktif + 1) % a.Tabs.Count);
                    break;
                case "l":
                    _alamat.Focus();
                    _alamat.SelectAll();
                    break;
                case "f11":
                    AturLayarPenuh(!_layarPenuh, false);
                    break;
                case "esc":
                    if (_layarPenuh) AturLayarPenuh(false, false);
                    else if (_modeFokus) AturModeFokus(false);
                    break;
            }
        }

        // ================= alamat =================

        private void PerbaruiAlamat()
        {
            var t = TabAktifRuntime();
            if (t == null || t.View == null || t.View.Source == null)
            {
                _alamat.Text = "";
                return;
            }
            string url = t.View.Source.ToString();
            _alamat.Text = HalamanAwal.ApakahHalamanAwal(url) ? "" : url;
        }

        private void NavigasiDariAlamat()
        {
            var a = AkunAktif();
            if (a == null) return;
            string url = NormalisasiAlamat(_alamat.Text);
            if (url == null) return;
            if (!a.Menyala)
            {
                NyalakanAkunAsync(a, url);
                return;
            }
            var t = TabAktifRuntime();
            if (t != null && t.Siap) t.View.CoreWebView2.Navigate(url);
        }

        private static string NormalisasiAlamat(string teks)
        {
            teks = (teks ?? "").Trim();
            if (teks.Length == 0) return null;
            if (teks.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                teks.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return teks;
            if (!teks.Contains(" ") && teks.Contains("."))
                return "https://" + teks;
            return "https://www.google.com/search?q=" + Uri.EscapeDataString(teks);
        }

        // ================= unduhan =================
        // Kalau IDM terpasang di laptop, unduhan diteruskan ke IDM (kencang,
        // bisa lanjut kalau putus). Kalau tidak, diunduh langsung oleh
        // aplikasi ke folder Downloads dengan pemberitahuan.
        private static string CariIdm()
        {
            string[] calon =
            {
                @"C:\Program Files (x86)\Internet Download Manager\IDMan.exe",
                @"C:\Program Files\Internet Download Manager\IDMan.exe",
            };
            foreach (string c in calon)
                if (File.Exists(c)) return c;
            return null;
        }

        private void TanganiUnduhan(CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                string namaFile = Path.GetFileName(e.ResultFilePath);
                if (string.IsNullOrWhiteSpace(namaFile)) namaFile = "unduhan";
                string folderUnduhan = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads");
                Directory.CreateDirectory(folderUnduhan);

                string idm = CariIdm();
                if (idm != null)
                {
                    e.Cancel = true;
                    e.Handled = true;
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = idm,
                        Arguments = "/d \"" + e.DownloadOperation.Uri + "\" /p \"" +
                            folderUnduhan + "\" /f \"" + namaFile + "\"",
                        UseShellExecute = true
                    });
                    TampilkanToast("⬇️ " + namaFile + " diunduh pakai IDM");
                    return;
                }

                string tujuan = Path.Combine(folderUnduhan, namaFile);
                int nomor = 1;
                while (File.Exists(tujuan))
                {
                    tujuan = Path.Combine(folderUnduhan,
                        Path.GetFileNameWithoutExtension(namaFile) + " (" + nomor + ")" +
                        Path.GetExtension(namaFile));
                    nomor++;
                }
                e.ResultFilePath = tujuan;
                e.Handled = true;
                TampilkanToast("⬇️ Mengunduh " + namaFile + "…");
                var operasi = e.DownloadOperation;
                operasi.StateChanged += (s, ev) =>
                {
                    try
                    {
                        if (operasi.State == CoreWebView2DownloadState.Completed)
                            TampilkanToast("✅ " + namaFile + " selesai — klik untuk buka folder",
                                () => Process.Start("explorer.exe",
                                    "/select,\"" + tujuan + "\""));
                        else if (operasi.State == CoreWebView2DownloadState.Interrupted)
                            TampilkanToast("⚠️ Unduhan " + namaFile + " terputus");
                    }
                    catch { /* abaikan */ }
                };
            }
            catch { /* biarkan perilaku bawaan */ }
        }

        // ================= VPN per akun (mesin Psiphon bawaan) =================
        // Tiap akun yang VPN-nya nyala menjalankan mesin Psiphon sendiri-sendiri
        // (psiphon-tunnel-core.exe di samping aplikasi) dengan negara pilihannya,
        // jadi antar akun bisa beda negara bersamaan. Tidak perlu aplikasi
        // Psiphon terpisah, dan tidak mengubah koneksi aplikasi lain di laptop.

        private static readonly string[][] DaftarNegaraVpn =
        {
            new[] { "US", "Amerika" },
            new[] { "JP", "Jepang" },
            new[] { "CA", "Canada" },
            new[] { "BE", "Belgia" },
            new[] { "NL", "Belanda" },
            new[] { "DE", "Jerman" },
            new[] { "GB", "Inggris" },
            new[] { "SG", "Singapura" },
            new[] { "AU", "Australia" },
            new[] { "FR", "Prancis" },
            new[] { "", "Otomatis (tercepat)" },
        };

        private static readonly string[][] DaftarNegaraProton =
        {
            new[] { "US", "Amerika" },
            new[] { "JP", "Jepang" },
            new[] { "CA", "Canada" },
            new[] { "NL", "Belanda" },
            new[] { "SG", "Singapura" },
            new[] { "MX", "Meksiko" },
            new[] { "NO", "Norwegia" },
            new[] { "CH", "Swiss" },
            new[] { "RO", "Rumania" },
            new[] { "PL", "Polandia" },
        };

        private static int PortTunnel(AkunRuntime a)
        {
            if (a.Data.ModeVpn == "warp") return 19200;
            if (a.Data.ModeVpn == "proton")
            {
                for (int i = 0; i < DaftarNegaraProton.Length; i++)
                    if (DaftarNegaraProton[i][0] == a.Data.NegaraVpn) return 19201 + i;
                return 19201;
            }
            return 19100 + a.Data.Id;
        }

        private static string FileProton(string kode)
        {
            string berkas = Path.Combine(Penyimpanan.FolderExe,
                "proton-" + (kode ?? "us").ToLowerInvariant() + ".conf");
            if (File.Exists(berkas)) return berkas;
            string umum = Path.Combine(Penyimpanan.FolderExe, "proton.conf");
            if (kode == "US" && File.Exists(umum)) return umum;
            return berkas;
        }

        private Process _tunnelWarp;
        private readonly Dictionary<string, Process> _tunnelProton =
            new Dictionary<string, Process>();

        private void MenuVpn(AkunRuntime a, Control sumber)
        {
            var menu = new ContextMenuStrip();
            var mati = new ToolStripMenuItem("Mati") { Checked = !a.Data.Vpn };
            mati.Click += (s, e) => AturVpnAsync(a, false, a.Data.ModeVpn, a.Data.NegaraVpn);
            menu.Items.Add(mati);
            menu.Items.Add(new ToolStripSeparator());
            var warp = new ToolStripMenuItem("⚡ Cepat (WARP)")
            { Checked = a.Data.Vpn && a.Data.ModeVpn == "warp" };
            warp.Click += (s, e) => AturVpnAsync(a, true, "warp", a.Data.NegaraVpn);
            menu.Items.Add(warp);
            foreach (var negara in DaftarNegaraProton)
            {
                string kode = negara[0];
                var item = new ToolStripMenuItem("⚡ Proton " + negara[1])
                {
                    Checked = a.Data.Vpn && a.Data.ModeVpn == "proton" &&
                        a.Data.NegaraVpn == kode
                };
                item.Click += (s, e) => AturVpnAsync(a, true, "proton", kode);
                menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator());
            foreach (var negara in DaftarNegaraVpn)
            {
                string kode = negara[0];
                var item = new ToolStripMenuItem(negara[1] + " (Psiphon)")
                {
                    Checked = a.Data.Vpn && a.Data.ModeVpn == "psiphon" &&
                        string.Equals(a.Data.NegaraVpn ?? "", kode,
                        StringComparison.OrdinalIgnoreCase)
                };
                item.Click += (s, e) => AturVpnAsync(a, true, "psiphon", kode);
                menu.Items.Add(item);
            }
            menu.Show(sumber, new Point(Math.Max(0, sumber.Width - 170), sumber.Height));
        }

        private async void AturVpnAsync(AkunRuntime a, bool nyala, string mode, string kodeNegara)
        {
            if (nyala && mode == "psiphon" &&
                !File.Exists(Path.Combine(Penyimpanan.FolderExe, "psiphon-tunnel-core.exe")))
            {
                MessageBox.Show(this,
                    "File mesin VPN (psiphon-tunnel-core.exe) tidak ditemukan di folder aplikasi.\r\n\r\n" +
                    "File itu satu paket dengan Multi Chrome. Ekstrak ulang ZIP-nya " +
                    "dan pastikan semua file .exe berada di folder yang sama.",
                    "VPN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (nyala && mode != "psiphon" &&
                !File.Exists(Path.Combine(Penyimpanan.FolderExe, "wireproxy.exe")))
            {
                MessageBox.Show(this,
                    "File mesin VPN cepat (wireproxy.exe) tidak ditemukan di folder aplikasi.\r\n\r\n" +
                    "File itu satu paket dengan Multi Chrome. Ekstrak ulang ZIP-nya " +
                    "dan pastikan semua file .exe berada di folder yang sama.",
                    "VPN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (nyala && mode == "proton" && !File.Exists(FileProton(kodeNegara)))
            {
                string namaFile = "proton-" + (kodeNegara ?? "us").ToLowerInvariant() + ".conf";
                MessageBox.Show(this,
                    "File konfigurasi Proton untuk negara ini (" + namaFile +
                    ") belum ada di folder aplikasi.\r\n\r\n" +
                    "Cara ambilnya:\r\n" +
                    "1. Login di account.protonvpn.com\r\n" +
                    "2. Menu Downloads -> WireGuard configuration\r\n" +
                    "3. Beri nama, pilih server negara ini, klik Create\r\n" +
                    "4. Ganti nama file hasil unduhan jadi " + namaFile + "\r\n" +
                    "5. Taruh di folder yang sama dengan MultiChrome.exe\r\n\r\n" +
                    "Cukup sekali per negara, setelah itu tinggal klik.",
                    "VPN Proton", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool berubah = a.Data.Vpn != nyala || a.Data.ModeVpn != mode ||
                !string.Equals(a.Data.NegaraVpn ?? "", kodeNegara ?? "",
                    StringComparison.OrdinalIgnoreCase);
            a.Data.Vpn = nyala;
            a.Data.ModeVpn = mode;
            a.Data.NegaraVpn = kodeNegara ?? "";
            a.Ip = null;
            a.Negara = null;
            JadwalkanSimpan();
            PerbaruiSemua();
            if (!berubah) return;

            HentikanTunnel(a);
            if (a.Menyala)
            {
                // Browser akun ini dibuat ulang dengan jalur baru.
                TutupSemuaTab(a);
                PerbaruiSemua();
                await Task.Delay(450);
                NyalakanAkunAsync(a, null);
            }
        }

        private async Task<bool> PortTerbukaAsync(int port)
        {
            try
            {
                using (var tcp = new TcpClient())
                {
                    var sambung = tcp.ConnectAsync("127.0.0.1", port);
                    var selesai = await Task.WhenAny(sambung, Task.Delay(800));
                    return selesai == sambung && tcp.Connected;
                }
            }
            catch { return false; }
        }

        // Menjalankan mesin Psiphon khusus akun ini. Mengembalikan true bila
        // tunnel siap dipakai (IP berhasil dicek lewat tunnel).
        private async Task<bool> MulaiTunnelAsync(AkunRuntime a)
        {
            if (a.Data.ModeVpn == "warp" || a.Data.ModeVpn == "proton")
                return await MulaiTunnelCepatAsync(a);
            int port = PortTunnel(a);
            if (await PortTerbukaAsync(port))
            {
                // Tunnel lama masih jalan (mis. aplikasi sempat tertutup paksa).
                return await TungguTunnelSiapAsync(a, 20);
            }

            string folderProfil = Path.Combine(Penyimpanan.ProfilRoot, "Chrome" + a.Data.Id);
            string folderData = Path.Combine(folderProfil, "psiphon-data");
            Directory.CreateDirectory(folderData);
            string fileConfig = Path.Combine(folderProfil, "psiphon-config.json");

            string config = "{\n" +
                "  \"LocalHttpProxyPort\": 0,\n" +
                "  \"LocalSocksProxyPort\": " + port + ",\n" +
                "  \"PropagationChannelId\": \"FFFFFFFFFFFFFFFF\",\n" +
                "  \"SponsorId\": \"FFFFFFFFFFFFFFFF\",\n" +
                "  \"EgressRegion\": \"" + (a.Data.NegaraVpn ?? "") + "\",\n" +
                "  \"RemoteServerListDownloadFilename\": \"remote_server_list\",\n" +
                "  \"RemoteServerListSignaturePublicKey\": \"MIICIDANBgkqhkiG9w0BAQEFAAOCAg0AMIICCAKCAgEAt7Ls+/39r+T6zNW7GiVpJfzq/xvL9SBH5rIFnk0RXYEYavax3WS6HOD35eTAqn8AniOwiH+DOkvgSKF2caqk/y1dfq47Pdymtwzp9ikpB1C5OfAysXzBiwVJlCdajBKvBZDerV1cMvRzCKvKwRmvDmHgphQQ7WfXIGbRbmmk6opMBh3roE42KcotLFtqp0RRwLtcBRNtCdsrVsjiI1Lqz/lH+T61sGjSjQ3CHMuZYSQJZo/KrvzgQXpkaCTdbObxHqb6/+i1qaVOfEsvjoiyzTxJADvSytVtcTjijhPEV6XskJVHE1Zgl+7rATr/pDQkw6DPCNBS1+Y6fy7GstZALQXwEDN/qhQI9kWkHijT8ns+i1vGg00Mk/6J75arLhqcodWsdeG/M/moWgqQAnlZAGVtJI1OgeF5fsPpXu4kctOfuZlGjVZXQNW34aOzm8r8S0eVZitPlbhcPiR4gT/aSMz/wd8lZlzZYsje/Jr8u/YtlwjjreZrGRmG8KMOzukV3lLmMppXFMvl4bxv6YFEmIuTsOhbLTwFgh7KYNjodLj/LsqRVfwz31PgWQFTEPICV7GCvgVlPRxnofqKSjgTWI4mxDhBpVcATvaoBl1L/6WLbFvBsoAUBItWwctO2xalKxF5szhGm8lccoc5MZr8kfE0uxMgsxz4er68iCID+rsCAQM=\",\n" +
                "  \"RemoteServerListUrl\": \"https://s3.amazonaws.com//psiphon/web/mjr4-p23r-puwl/server_list_compressed\",\n" +
                "  \"DataStoreDirectory\": \"" + folderData.Replace("\\", "\\\\") + "\",\n" +
                "  \"UseIndistinguishableTLS\": true\n" +
                "}";
            File.WriteAllText(fileConfig, config);

            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Penyimpanan.FolderExe, "psiphon-tunnel-core.exe"),
                Arguments = "-config \"" + fileConfig + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = folderProfil
            };
            a.Tunnel = Process.Start(psi);
            a.Tunnel.OutputDataReceived += (s, e) => { };
            a.Tunnel.ErrorDataReceived += (s, e) => { };
            a.Tunnel.BeginOutputReadLine();
            a.Tunnel.BeginErrorReadLine();

            return await TungguTunnelSiapAsync(a, 60);
        }

        // VPN cepat (WARP / Proton) memakai mesin wireproxy bawaan.
        // Satu mesin bersama untuk semua akun yang memakai mode yang sama.
        private async Task<bool> MulaiTunnelCepatAsync(AkunRuntime a)
        {
            bool warp = a.Data.ModeVpn == "warp";
            int port = PortTunnel(a);
            if (await PortTerbukaAsync(port))
                return await TungguTunnelSiapAsync(a, 20);

            string folder = Path.Combine(Penyimpanan.ProfilRoot,
                warp ? "warp" : "proton-" + (a.Data.NegaraVpn ?? "us").ToLowerInvariant());
            Directory.CreateDirectory(folder);
            string fileSumber;

            if (warp)
            {
                fileSumber = Path.Combine(folder, "wgcf-profile.conf");
                if (!File.Exists(fileSumber))
                {
                    // Daftar WARP gratis otomatis (sekali saja) lalu buat profil.
                    if (!File.Exists(Path.Combine(folder, "wgcf-account.toml")))
                        await JalankanTungguAsync("wgcf.exe", "register --accept-tos", folder);
                    await JalankanTungguAsync("wgcf.exe", "generate", folder);
                    if (!File.Exists(fileSumber)) return false;
                }
            }
            else
            {
                fileSumber = FileProton(a.Data.NegaraVpn);
                if (!File.Exists(fileSumber)) return false;
            }

            string isi = File.ReadAllText(fileSumber);
            string fileConfig = Path.Combine(folder, "wireproxy.conf");
            File.WriteAllText(fileConfig, isi.TrimEnd() +
                "\n\n[Socks5]\nBindAddress = 127.0.0.1:" + port + "\n");

            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Penyimpanan.FolderExe, "wireproxy.exe"),
                Arguments = "-c \"" + fileConfig + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = folder
            };
            var proses = Process.Start(psi);
            proses.OutputDataReceived += (s, e) => { };
            proses.ErrorDataReceived += (s, e) => { };
            proses.BeginOutputReadLine();
            proses.BeginErrorReadLine();
            if (warp) _tunnelWarp = proses;
            else _tunnelProton[a.Data.NegaraVpn ?? "US"] = proses;

            return await TungguTunnelSiapAsync(a, 45);
        }

        private async Task JalankanTungguAsync(string exe, string argumen, string folder)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = Path.Combine(Penyimpanan.FolderExe, exe),
                    Arguments = argumen,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = folder
                };
                using (var p = Process.Start(psi))
                {
                    p.OutputDataReceived += (s, e) => { };
                    p.ErrorDataReceived += (s, e) => { };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    await Task.Run(() => p.WaitForExit(60000));
                }
            }
            catch { /* abaikan, dicek dari file hasil */ }
        }

        private void HentikanTunnelCepat()
        {
            try { if (_tunnelWarp != null && !_tunnelWarp.HasExited) _tunnelWarp.Kill(); } catch { }
            foreach (var p in _tunnelProton.Values)
                try { if (p != null && !p.HasExited) p.Kill(); } catch { }
            _tunnelWarp = null;
            _tunnelProton.Clear();
        }

        private async Task<bool> TungguTunnelSiapAsync(AkunRuntime a, int batasDetik)
        {
            var mulai = DateTime.UtcNow;
            while ((DateTime.UtcNow - mulai).TotalSeconds < batasDetik)
            {
                if (await CekIpLewatTunnelAsync(a)) return true;
                await Task.Delay(3000);
            }
            return false;
        }

        private async Task<bool> CekIpLewatTunnelAsync(AkunRuntime a)
        {
            var handler = new HttpClientHandler
            {
                UseProxy = true,
                Proxy = new System.Net.WebProxy("socks5://127.0.0.1:" + PortTunnel(a))
            };
            using (var http = new HttpClient(handler))
            {
                http.Timeout = TimeSpan.FromSeconds(10);
                return await CekIpDariLayananAsync(http, a);
            }
        }

        // Coba beberapa layanan cek IP bergantian (sebagian memblokir IP VPN).
        private async Task<bool> CekIpDariLayananAsync(HttpClient http, AkunRuntime a)
        {
            string[] urls =
            {
                "http://ip-api.com/json/?fields=status,query,country,countryCode",
                "https://ipwho.is/",
                "https://ipapi.co/json/"
            };
            foreach (string url in urls)
            {
                try
                {
                    string json = await http.GetStringAsync(url);
                    using (var doc = JsonDocument.Parse(json))
                    {
                        var root = doc.RootElement;
                        JsonElement el;
                        string ip = null, negara = null;
                        if (root.TryGetProperty("ip", out el)) ip = el.GetString();
                        else if (root.TryGetProperty("query", out el)) ip = el.GetString();
                        if (root.TryGetProperty("country_name", out el)) negara = el.GetString();
                        else if (root.TryGetProperty("country", out el)) negara = el.GetString();
                        if (!string.IsNullOrEmpty(ip))
                        {
                            a.Ip = ip;
                            a.Negara = Bantu.NamaNegaraIndonesia(negara);
                            return true;
                        }
                    }
                }
                catch { /* coba layanan berikutnya */ }
            }
            return false;
        }

        private void HentikanTunnel(AkunRuntime a)
        {
            try
            {
                if (a.Tunnel != null && !a.Tunnel.HasExited)
                    a.Tunnel.Kill();
            }
            catch { /* abaikan */ }
            a.Tunnel = null;
        }

        // ================= IP + negara =================

        private void PerbaruiLabelIp(AkunRuntime a)
        {
            if (a == null || !a.Menyala)
            {
                _labelIp.Text = "IP: —";
                return;
            }
            if (!string.IsNullOrEmpty(a.Ip))
            {
                _labelIp.Text = "🌐 " + a.Ip +
                    (string.IsNullOrEmpty(a.Negara) ? "" : " • " + a.Negara) +
                    (a.Data.Vpn ? " (VPN)" : "");
            }
            else if (!string.IsNullOrEmpty(a.Negara))
            {
                _labelIp.Text = "🌐 " + a.Negara + (a.Data.Vpn ? " (VPN)" : "");
            }
            else
            {
                _labelIp.Text = "IP: mengecek…";
            }
        }

        private async void RefreshIpAsync(AkunRuntime a)
        {
            if (a == null || !a.Menyala) return;
            if (AkunAktif() == a) PerbaruiLabelIp(a);
            try
            {
                if (a.Data.Vpn)
                {
                    bool ok = await CekIpLewatTunnelAsync(a);
                    if (!ok) { a.Ip = null; a.Negara = "IP tidak terbaca"; }
                    if (AkunAktif() == a) PerbaruiLabelIp(a);
                    PerbaruiSemua();
                    return;
                }
                await CekIpDariLayananAsync(HttpLangsung, a);
            }
            catch
            {
                a.Ip = null;
                a.Negara = "IP tidak terbaca";
            }
            if (AkunAktif() == a) PerbaruiLabelIp(a);
            PerbaruiSemua();
        }

        // ================= screenshot =================

        private async void ScreenshotAsync()
        {
            var a = AkunAktif();
            var t = TabAktifRuntime();
            if (a == null || t == null || !t.Siap)
            {
                MessageBox.Show(this, "Tidak ada halaman yang bisa di-screenshot. Nyalakan akun dulu.",
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                string folder = Path.Combine(Penyimpanan.FolderExe, "Screenshots");
                Directory.CreateDirectory(folder);
                string namaBersih = string.Join("_",
                    a.Data.Nama.Split(Path.GetInvalidFileNameChars()));
                string file = Path.Combine(folder,
                    DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + namaBersih + ".png");

                using (var fs = new FileStream(file, FileMode.Create, FileAccess.Write))
                {
                    await t.View.CoreWebView2.CapturePreviewAsync(
                        CoreWebView2CapturePreviewImageFormat.Png, fs);
                }

                string fileShot = file;
                TampilkanToast("📸 Screenshot tersimpan — klik untuk buka folder", () =>
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + fileShot + "\"")
                    {
                        UseShellExecute = true
                    });
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Screenshot gagal: " + ex.Message,
                    "Multi Chrome", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
