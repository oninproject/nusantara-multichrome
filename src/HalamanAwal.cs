using System;
using System.Drawing;
using System.IO;
using System.Text;

namespace MultiChrome
{
    internal static class HalamanAwal
    {
        public static string PathFile
        {
            get { return Path.Combine(Penyimpanan.FolderExe, "start.html"); }
        }

        public static string UrlFile
        {
            get { return new Uri(PathFile).AbsoluteUri; }
        }

        public static bool ApakahHalamanAwal(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.IndexOf("start.html", StringComparison.OrdinalIgnoreCase) >= 0
                && url.StartsWith("file:", StringComparison.OrdinalIgnoreCase);
        }

        private static string Hex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        private static string EscapeHtml(string s)
        {
            if (s == null) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                    .Replace("\"", "&quot;");
        }

        private static string DomainDari(string url)
        {
            try { return new Uri(url).Host; }
            catch { return ""; }
        }

        public static void Tulis(Pengaturan p, Palet palet)
        {
            try
            {
                var sb = new StringBuilder();
                string aksen = Hex(palet.Aksen);
                string teks = Hex(palet.Teks);
                string redup = Hex(palet.TeksRedup);
                string kartu = palet.Gelap ? "rgba(255,255,255,0.07)" : "rgba(255,255,255,0.75)";
                string kartuHover = palet.Gelap ? "rgba(255,255,255,0.14)" : "rgba(255,255,255,0.95)";
                string latarCss;
                if (p.LatarGambar && File.Exists(Path.Combine(Penyimpanan.FolderExe, "latar.jpg")))
                {
                    latarCss = "background: linear-gradient(rgba(10,14,22,0.45), rgba(10,14,22,0.65)), url('latar.jpg') center/cover fixed no-repeat;";
                    teks = "#FFFFFF";
                    redup = "#D7DEE9";
                    kartu = "rgba(20,26,38,0.55)";
                    kartuHover = "rgba(20,26,38,0.8)";
                }
                else if (palet.Gelap)
                {
                    latarCss = "background: radial-gradient(1100px 600px at 50% -10%, #2b3a55 0%, #161c28 55%, #10141e 100%);";
                }
                else
                {
                    latarCss = "background: radial-gradient(1100px 600px at 50% -10%, #ffffff 0%, #e8eef8 55%, #dbe5f3 100%);";
                }

                sb.Append("<!DOCTYPE html><html lang=\"id\"><head><meta charset=\"utf-8\">");
                string namaApp = EscapeHtml(string.IsNullOrWhiteSpace(p.NamaAplikasi) ? "Multi Chrome" : p.NamaAplikasi);
                sb.Append("<title>Halaman Awal — ").Append(namaApp).Append("</title><style>");
                sb.Append("*{box-sizing:border-box}body{margin:0;font-family:'Segoe UI',Arial,sans-serif;color:")
                  .Append(teks).Append(";").Append(latarCss)
                  .Append("min-height:100vh;display:flex;flex-direction:column;align-items:center;padding:48px 20px 40px}");
                sb.Append(".logo{width:104px;height:104px;filter:drop-shadow(0 12px 28px rgba(0,0,0,0.4));animation:denyut 3.2s ease-in-out infinite}");
                sb.Append("@keyframes denyut{0%,100%{transform:scale(1)}50%{transform:scale(1.06) rotate(-1.5deg)}}");
                sb.Append(".partikel{position:fixed;border-radius:50%;pointer-events:none;opacity:.55;animation:melayang linear infinite}");
                sb.Append("@keyframes melayang{from{transform:translateY(20px)}to{transform:translateY(-110vh)}}");
                sb.Append("h1{margin:16px 0 2px;font-size:34px;font-weight:700;letter-spacing:.3px;background:linear-gradient(90deg,#EA4335,#FBBC05,#34A853,#4285F4);-webkit-background-clip:text;background-clip:text;color:transparent}");
                sb.Append(".sapa{color:").Append(redup).Append(";font-size:16px;margin:0}");
                sb.Append(".jam{font-size:88px;font-weight:200;margin:22px 0 0;line-height:1;text-shadow:0 6px 30px rgba(0,0,0,0.35)}");
                sb.Append(".tanggal{color:").Append(redup).Append(";font-size:15px;margin:6px 0 0}");
                sb.Append("form{margin:30px 0 8px;width:min(560px,92vw);display:flex;gap:8px}");
                sb.Append("input[type=text]{flex:1;padding:14px 18px;border-radius:999px;border:1px solid rgba(128,140,160,.45);")
                  .Append("background:").Append(kartu).Append(";color:").Append(teks).Append(";font-size:16px;outline:none}");
                sb.Append("input[type=text]:focus{border-color:").Append(aksen).Append("}");
                sb.Append("button{padding:14px 22px;border-radius:999px;border:none;background:").Append(aksen)
                  .Append(";color:#fff;font-size:15px;font-weight:600;cursor:pointer}");
                sb.Append(".grid{margin-top:30px;display:grid;grid-template-columns:repeat(auto-fill,minmax(104px,1fr));gap:14px;width:min(760px,94vw)}");
                sb.Append(".fav{display:flex;flex-direction:column;align-items:center;gap:9px;padding:18px 8px 14px;border-radius:18px;")
                  .Append("background:").Append(kartu).Append(";color:").Append(teks)
                  .Append(";text-decoration:none;font-size:13.5px;transition:transform .15s,background .15s;")
                  .Append("backdrop-filter:blur(14px);-webkit-backdrop-filter:blur(14px);border:1px solid rgba(255,255,255,0.18);box-shadow:0 8px 24px rgba(0,0,0,0.18)}");
                sb.Append(".fav:hover{background:").Append(kartuHover).Append(";transform:translateY(-3px)}");
                sb.Append(".fav img{width:34px;height:34px;border-radius:8px}");
                sb.Append(".kaki{margin-top:auto;padding-top:36px;color:").Append(redup).Append(";font-size:12.5px}");
                sb.Append("</style></head><body>");

                // Logo M warna Chrome (SVG)
                sb.Append("<svg class=\"logo\" viewBox=\"0 0 1024 1024\">");
                sb.Append("<polygon fill=\"#EA4335\" points=\"140,824 140,200 290,200 290,824\"/>");
                sb.Append("<polygon fill=\"#FBBC05\" points=\"290,200 340,200 512,470 512,700 290,430\"/>");
                sb.Append("<polygon fill=\"#34A853\" points=\"734,200 684,200 512,470 512,700 734,430\"/>");
                sb.Append("<polygon fill=\"#4285F4\" points=\"734,200 884,200 884,824 734,824\"/>");
                sb.Append("</svg>");

                // Partikel melayang halus
                var acak = new Random(42);
                string[] warnaPartikel = { "#EA4335", "#FBBC05", "#34A853", "#4285F4" };
                for (int i = 0; i < 16; i++)
                {
                    int ukuran = acak.Next(4, 10);
                    sb.Append("<span class=\"partikel\" style=\"left:").Append(acak.Next(2, 97))
                      .Append("vw;bottom:-20px;width:").Append(ukuran).Append("px;height:").Append(ukuran)
                      .Append("px;background:").Append(warnaPartikel[i % 4])
                      .Append(";animation-duration:").Append(acak.Next(14, 30))
                      .Append("s;animation-delay:-").Append(acak.Next(0, 24)).Append("s\"></span>");
                }
                sb.Append("<h1>").Append(namaApp).Append("</h1>");
                sb.Append("<p class=\"sapa\" id=\"sapa\"></p>");
                sb.Append("<div class=\"jam\" id=\"jam\"></div>");
                sb.Append("<div class=\"tanggal\" id=\"tanggal\"></div>");

                sb.Append("<form action=\"https://www.google.com/search\" method=\"get\">");
                sb.Append("<input type=\"text\" name=\"q\" placeholder=\"Cari di Google atau ketik alamat di kolom atas…\" autofocus>");
                sb.Append("<button type=\"submit\">Cari</button></form>");

                sb.Append("<div class=\"grid\">");
                foreach (var f in p.Favorit)
                {
                    string domain = DomainDari(f.Url);
                    sb.Append("<a class=\"fav\" href=\"").Append(EscapeHtml(f.Url)).Append("\">");
                    if (domain.Length > 0)
                        sb.Append("<img src=\"https://www.google.com/s2/favicons?domain=")
                          .Append(EscapeHtml(domain)).Append("&sz=64\" alt=\"\">");
                    sb.Append("<span>").Append(EscapeHtml(f.Nama)).Append("</span></a>");
                }
                sb.Append("</div>");

                sb.Append("<div class=\"kaki\">Semua akunmu, satu jendela.</div>");

                sb.Append("<script>");
                sb.Append("function perbarui(){var s=new Date();");
                sb.Append("var jam=s.getHours();");
                sb.Append("var sapa=jam<11?'Selamat pagi':jam<15?'Selamat siang':jam<19?'Selamat sore':'Selamat malam';");
                sb.Append("document.getElementById('sapa').textContent=sapa+', Nino';");
                sb.Append("document.getElementById('jam').textContent=")
                  .Append("String(jam).padStart(2,'0')+':'+String(s.getMinutes()).padStart(2,'0');");
                sb.Append("document.getElementById('tanggal').textContent=")
                  .Append("s.toLocaleDateString('id-ID',{weekday:'long',day:'numeric',month:'long',year:'numeric'});}");
                sb.Append("perbarui();setInterval(perbarui,10000);");
                sb.Append("</script></body></html>");

                File.WriteAllText(PathFile, sb.ToString(), Encoding.UTF8);
            }
            catch { /* abaikan */ }
        }
    }
}
