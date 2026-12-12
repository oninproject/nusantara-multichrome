using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MultiChrome
{
    internal class Favorit
    {
        public string Nama { get; set; }
        public string Url { get; set; }
    }

    internal class AkunData
    {
        public int Id { get; set; }
        public string Nama { get; set; }
        public string Grup { get; set; } = "Umum";
        public bool Vpn { get; set; }
        public string NegaraVpn { get; set; } = "US";
        public string ModeVpn { get; set; } = "psiphon"; // psiphon | warp | proton
        public string Warna { get; set; }
        public List<string> Tabs { get; set; } = new List<string>();
        public int TabAktif { get; set; }
    }

    internal class Pengaturan
    {
        public string Tema { get; set; } = "gelap";
        public string Aksen { get; set; } = "hijau";
        public string Huruf { get; set; } = "sedang";
        public bool LatarGambar { get; set; }
        public string NamaAplikasi { get; set; } = "Multi Chrome";
        public bool SuaraKlik { get; set; } = true;
        public string TanggalStatistik { get; set; }
        public long DetikOnline { get; set; }
        public List<Favorit> Favorit { get; set; } = new List<Favorit>();
        public List<string> GrupTerlipat { get; set; } = new List<string>();
        public List<AkunData> Akun { get; set; } = new List<AkunData>();
    }

    internal static class Penyimpanan
    {
        public static string FolderExe { get { return AppContext.BaseDirectory; } }
        public static string FileJson { get { return Path.Combine(FolderExe, "data.json"); } }
        public static string FileTxtLama { get { return Path.Combine(FolderExe, "data-akun.txt"); } }
        public static string ProfilRoot { get { return Path.Combine(FolderExe, "ProfilAkun"); } }

        private static readonly JsonSerializerOptions OpsiJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static Pengaturan Muat()
        {
            Pengaturan p = null;
            try
            {
                if (File.Exists(FileJson))
                    p = JsonSerializer.Deserialize<Pengaturan>(File.ReadAllText(FileJson, Encoding.UTF8), OpsiJson);
            }
            catch { p = null; }

            if (p == null)
            {
                p = new Pengaturan();
                // Migrasi dari format lama data-akun.txt (id|nama)
                try
                {
                    if (File.Exists(FileTxtLama))
                    {
                        foreach (var line in File.ReadAllLines(FileTxtLama, Encoding.UTF8))
                        {
                            var bagian = line.Split(new[] { '|' }, 2);
                            int id;
                            if (bagian.Length == 2 && int.TryParse(bagian[0], out id))
                            {
                                p.Akun.Add(new AkunData
                                {
                                    Id = id,
                                    Nama = string.IsNullOrWhiteSpace(bagian[1]) ? "Chrome " + id : bagian[1],
                                    Grup = "Umum"
                                });
                            }
                        }
                    }
                }
                catch { /* abaikan */ }
            }

            if (p.Akun == null) p.Akun = new List<AkunData>();
            if (p.Favorit == null) p.Favorit = new List<Favorit>();
            if (p.GrupTerlipat == null) p.GrupTerlipat = new List<string>();
            foreach (var a in p.Akun)
            {
                if (string.IsNullOrWhiteSpace(a.Grup)) a.Grup = "Umum";
                if (a.Tabs == null) a.Tabs = new List<string>();
            }

            if (p.Akun.Count == 0)
            {
                for (int i = 1; i <= 5; i++)
                    p.Akun.Add(new AkunData { Id = i, Nama = "Chrome " + i, Grup = "Umum" });
            }
            if (p.Favorit.Count == 0)
            {
                p.Favorit.Add(new Favorit { Nama = "Google", Url = "https://www.google.com" });
                p.Favorit.Add(new Favorit { Nama = "YouTube", Url = "https://www.youtube.com" });
                p.Favorit.Add(new Favorit { Nama = "X", Url = "https://x.com" });
                p.Favorit.Add(new Favorit { Nama = "Telegram", Url = "https://web.telegram.org" });
                p.Favorit.Add(new Favorit { Nama = "Gmail", Url = "https://mail.google.com" });
                p.Favorit.Add(new Favorit { Nama = "Facebook", Url = "https://www.facebook.com" });
                p.Favorit.Add(new Favorit { Nama = "WhatsApp", Url = "https://web.whatsapp.com" });
            }
            return p;
        }

        public static void Simpan(Pengaturan p)
        {
            try
            {
                File.WriteAllText(FileJson, JsonSerializer.Serialize(p, OpsiJson), Encoding.UTF8);
            }
            catch { /* abaikan */ }
        }
    }

    internal class Palet
    {
        public Color SidebarAtas, SidebarBawah, Baris, BarisHover, BarisMati;
        public Color Teks, TeksRedup, TeksMati, Garis;
        public Color Toolbar, TabBar, TabAktif, TabTidakAktif;
        public Color KotakAlamat, KotakAlamatTeks;
        public Color Aksen, AksenHover;
        public bool Gelap;

        public static Color WarnaAksen(string nama)
        {
            switch ((nama ?? "").ToLowerInvariant())
            {
                case "biru": return Color.FromArgb(37, 99, 235);
                case "ungu": return Color.FromArgb(124, 58, 237);
                case "oranye": return Color.FromArgb(234, 88, 12);
                case "merah": return Color.FromArgb(220, 38, 38);
                case "cyan": return Color.FromArgb(8, 145, 178);
                case "pink": return Color.FromArgb(219, 39, 119);
                case "kuning": return Color.FromArgb(217, 164, 6);
                default: return Color.FromArgb(46, 125, 79); // hijau
            }
        }

        public static Palet Ambil(string tema, string aksen)
        {
            var p = new Palet();
            p.Aksen = WarnaAksen(aksen);
            p.AksenHover = Campur(p.Aksen, Color.White, 0.18f);
            p.Gelap = !string.Equals(tema, "terang", StringComparison.OrdinalIgnoreCase);
            string t = (tema ?? "").ToLowerInvariant();
            if (t == "midnight" || t == "sunset" || t == "ocean" || t == "sakura")
            {
                // Tema musiman: semua gelap, beda nuansa warna.
                if (t == "midnight")
                {
                    p.SidebarAtas = Color.FromArgb(30, 27, 58); p.SidebarBawah = Color.FromArgb(15, 13, 34);
                    p.Baris = Color.FromArgb(44, 40, 78); p.BarisHover = Color.FromArgb(58, 52, 102);
                    p.BarisMati = Color.FromArgb(32, 29, 58); p.Garis = Color.FromArgb(76, 68, 128);
                    p.Toolbar = Color.FromArgb(34, 30, 64); p.TabBar = Color.FromArgb(22, 19, 44);
                    p.TabAktif = Color.FromArgb(56, 50, 96); p.TabTidakAktif = Color.FromArgb(32, 28, 58);
                    p.KotakAlamat = Color.FromArgb(20, 17, 40);
                }
                else if (t == "sunset")
                {
                    p.SidebarAtas = Color.FromArgb(62, 34, 40); p.SidebarBawah = Color.FromArgb(34, 20, 28);
                    p.Baris = Color.FromArgb(78, 44, 48); p.BarisHover = Color.FromArgb(98, 56, 58);
                    p.BarisMati = Color.FromArgb(54, 32, 38); p.Garis = Color.FromArgb(122, 74, 74);
                    p.Toolbar = Color.FromArgb(66, 38, 44); p.TabBar = Color.FromArgb(44, 26, 34);
                    p.TabAktif = Color.FromArgb(92, 54, 60); p.TabTidakAktif = Color.FromArgb(58, 34, 42);
                    p.KotakAlamat = Color.FromArgb(40, 24, 32);
                }
                else if (t == "ocean")
                {
                    p.SidebarAtas = Color.FromArgb(14, 48, 64); p.SidebarBawah = Color.FromArgb(8, 28, 42);
                    p.Baris = Color.FromArgb(20, 64, 84); p.BarisHover = Color.FromArgb(28, 84, 108);
                    p.BarisMati = Color.FromArgb(14, 44, 60); p.Garis = Color.FromArgb(38, 104, 132);
                    p.Toolbar = Color.FromArgb(16, 56, 76); p.TabBar = Color.FromArgb(10, 36, 52);
                    p.TabAktif = Color.FromArgb(26, 80, 104); p.TabTidakAktif = Color.FromArgb(16, 50, 68);
                    p.KotakAlamat = Color.FromArgb(9, 32, 46);
                }
                else // sakura
                {
                    p.SidebarAtas = Color.FromArgb(66, 36, 58); p.SidebarBawah = Color.FromArgb(40, 22, 38);
                    p.Baris = Color.FromArgb(84, 48, 72); p.BarisHover = Color.FromArgb(106, 62, 92);
                    p.BarisMati = Color.FromArgb(58, 34, 52); p.Garis = Color.FromArgb(134, 84, 116);
                    p.Toolbar = Color.FromArgb(72, 42, 64); p.TabBar = Color.FromArgb(48, 28, 44);
                    p.TabAktif = Color.FromArgb(98, 58, 86); p.TabTidakAktif = Color.FromArgb(62, 38, 56);
                    p.KotakAlamat = Color.FromArgb(44, 26, 40);
                }
                p.Teks = Color.White;
                p.TeksRedup = Color.FromArgb(205, 198, 214);
                p.TeksMati = Color.FromArgb(158, 148, 168);
                p.KotakAlamatTeks = Color.White;
            }
            else if (p.Gelap)
            {
                p.SidebarAtas = Color.FromArgb(34, 41, 56);
                p.SidebarBawah = Color.FromArgb(20, 25, 36);
                p.Baris = Color.FromArgb(43, 52, 70);
                p.BarisHover = Color.FromArgb(56, 68, 90);
                p.BarisMati = Color.FromArgb(35, 41, 54);
                p.Teks = Color.White;
                p.TeksRedup = Color.FromArgb(159, 176, 195);
                p.TeksMati = Color.FromArgb(120, 132, 150);
                p.Garis = Color.FromArgb(61, 74, 99);
                p.Toolbar = Color.FromArgb(38, 45, 60);
                p.TabBar = Color.FromArgb(28, 34, 47);
                p.TabAktif = Color.FromArgb(52, 62, 82);
                p.TabTidakAktif = Color.FromArgb(36, 43, 58);
                p.KotakAlamat = Color.FromArgb(24, 29, 40);
                p.KotakAlamatTeks = Color.White;
            }
            else
            {
                p.SidebarAtas = Color.FromArgb(244, 246, 251);
                p.SidebarBawah = Color.FromArgb(228, 234, 244);
                p.Baris = Color.White;
                p.BarisHover = Color.FromArgb(232, 238, 248);
                p.BarisMati = Color.FromArgb(238, 241, 246);
                p.Teks = Color.FromArgb(28, 36, 48);
                p.TeksRedup = Color.FromArgb(91, 107, 130);
                p.TeksMati = Color.FromArgb(140, 152, 170);
                p.Garis = Color.FromArgb(205, 214, 228);
                p.Toolbar = Color.FromArgb(240, 242, 245);
                p.TabBar = Color.FromArgb(222, 228, 238);
                p.TabAktif = Color.White;
                p.TabTidakAktif = Color.FromArgb(210, 218, 231);
                p.KotakAlamat = Color.White;
                p.KotakAlamatTeks = Color.FromArgb(28, 36, 48);
            }
            return p;
        }

        public static Color Campur(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private static readonly Color[] WarnaAvatar =
        {
            Color.FromArgb(234, 67, 53),   // merah
            Color.FromArgb(251, 188, 5),   // kuning
            Color.FromArgb(52, 168, 83),   // hijau
            Color.FromArgb(66, 133, 244),  // biru
            Color.FromArgb(124, 58, 237),  // ungu
            Color.FromArgb(234, 88, 12),   // oranye
            Color.FromArgb(8, 145, 178),   // cyan
            Color.FromArgb(219, 39, 119),  // pink
        };

        public static Color AvatarUntuk(int id)
        {
            int i = ((id % WarnaAvatar.Length) + WarnaAvatar.Length) % WarnaAvatar.Length;
            return WarnaAvatar[i];
        }
    }

    internal static class Bantu
    {
        public static float SkalaHuruf(string huruf)
        {
            switch ((huruf ?? "").ToLowerInvariant())
            {
                case "kecil": return 0.9f;
                case "besar": return 1.15f;
                default: return 1.0f;
            }
        }

        public static string NamaNegaraDariKode(string kode)
        {
            switch ((kode ?? "").ToUpperInvariant())
            {
                case "US": return "Amerika";
                case "JP": return "Jepang";
                case "CA": return "Canada";
                case "BE": return "Belgia";
                case "NL": return "Belanda";
                case "DE": return "Jerman";
                case "GB": return "Inggris";
                case "SG": return "Singapura";
                case "AU": return "Australia";
                case "FR": return "Prancis";
                case "RO": return "Rumania";
                case "PL": return "Polandia";
                case "MX": return "Meksiko";
                case "NO": return "Norwegia";
                case "CH": return "Swiss";
                case "": return "Otomatis";
                default: return kode;
            }
        }

        public static string NamaNegaraIndonesia(string inggris)
        {
            if (string.IsNullOrEmpty(inggris)) return inggris;
            switch (inggris)
            {
                case "United States": return "Amerika";
                case "Japan": return "Jepang";
                case "Canada": return "Canada";
                case "Belgium": return "Belgia";
                case "Singapore": return "Singapura";
                case "Indonesia": return "Indonesia";
                case "Netherlands": return "Belanda";
                case "Germany": return "Jerman";
                case "United Kingdom": return "Inggris";
                case "France": return "Prancis";
                case "Australia": return "Australia";
                case "Malaysia": return "Malaysia";
                case "South Korea": return "Korea Selatan";
                case "India": return "India";
                case "Brazil": return "Brasil";
                case "Spain": return "Spanyol";
                case "Italy": return "Italia";
                case "Poland": return "Polandia";
                case "Romania": return "Rumania";
                case "Switzerland": return "Swiss";
                case "Hong Kong": return "Hong Kong";
                case "Taiwan": return "Taiwan";
                case "Thailand": return "Thailand";
                case "Vietnam": return "Vietnam";
                case "Philippines": return "Filipina";
                default: return inggris;
            }
        }
    }
}
