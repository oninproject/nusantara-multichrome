# 🌸 Nusantara MultiChrome

**Semua akun dalam satu jendela.** Nusantara MultiChrome adalah aplikasi Windows buatan **Onin Project** untuk membuka banyak akun browser sekaligus — daftar akun di kiri, browsernya terbuka di sampingnya, di dalam aplikasi yang sama. Klik akun lain, isinya langsung berganti. Nggak ada jendela baru, nggak ribet.

> *Nusantara itu khas kita. Kalau buat dan build sesuatu, pakai nama itu.*

![Contoh antarmuka Nusantara MultiChrome](docs/contoh-antarmuka.png)

*Gambar ilustrasi antarmuka (tema Sakura) — bukan tangkapan layar akun asli.*

## ✨ Fitur

- **Akun tanpa batas praktis** — Chrome 1, 2, 3, … tambah sendiri di aplikasi, nama bisa diganti.
- **Login terpisah tiap akun** — profil tiap akun tersimpan sendiri-sendiri, tidak tercampur.
- **Off per akun** — matikan browser akun yang tidak dipakai buat hemat RAM, login tetap tersimpan. Hapus akun menghapus loginnya juga (dengan konfirmasi).
- **Grup akun + seret urutan** — kelompokkan akun (mis. Pribadi, Kerja), urutan digeser dengan drag.
- **Sidebar pintar** — menyusut otomatis jadi kolom nomor, melebar saat mouse mendekat; bisa dikunci.
- **Tab di dalam akun** — banyak tab per akun, pintasan Ctrl+T / Ctrl+W / Ctrl+Tab / Ctrl+L, F11 layar penuh.
- **Favorit bersama** — tampil di semua akun dan di halaman awal.
- **Screenshot** halaman sekali klik.
- **Tema & tampilan** — gelap/terang/Midnight/Sunset/Ocean/Sakura, warna aksen, latar, ukuran huruf, nama aplikasi bisa diganti.
- **Indikator IP + negara** di kanan atas.
- **Bersih-bersih per akun** (klik kanan): cache saja (login aman), history & unduhan, cookies & data situs (logout, ada peringatan), atau semua data.
- **Unduhan** diteruskan ke IDM bila terpasang; bila tidak, masuk folder Downloads.

## 🌐 VPN per akun — beda negara bersamaan

VPN dipilih **per akun, tidak pernah global**. Chrome 1 bisa Amerika, Chrome 2 Jepang, Chrome 3 Belanda — bersamaan, dan aplikasi lain di laptop tidak ikut berubah.

Tiga jalur:

1. **Psiphon** (mesin tertanam) — Amerika, Jepang, Kanada, Belgia, Belanda, Jerman, Inggris, Singapura, Australia, Prancis, atau Otomatis. Gratis, kecepatan terbatas (~2 Mbps per akun), cukup buat browsing.
2. **Proton** (cepat) — memakai file config WireGuard dari akun Proton **milik pengguna sendiri** (lihat Keamanan di bawah).
3. **Cloudflare WARP** (cepat) — negara otomatis.

## 📖 Tutorial VPN langkah demi langkah

VPN selalu dipilih **per akun**: klik tombol **🌐** di akun yang mau diubah, lalu pilih jalurnya. Akun lain tidak ikut berubah. Buat mematikan, pilih **Mati** di menu yang sama.

### 1️⃣ Psiphon — paling gampang, tanpa persiapan

**Yang harus disiapkan:** tidak ada. Tidak perlu akun, tidak perlu file apa pun.

1. Klik tombol **🌐** di akun yang mau memakai VPN.
2. Pilih **Psiphon**, lalu pilih negara (Amerika, Jepang, Singapura, Belanda, dll) atau **Otomatis**.
3. Tunggu sebentar sampai tersambung — indikator IP + negara di kanan atas akan berubah.
4. Selesai. Akun itu sekarang jalan lewat negara pilihanmu.

Catatan: Psiphon gratis tapi kecepatannya terbatas, cukup buat browsing biasa.

### 2️⃣ Proton — cepat, perlu config dari akunmu sendiri

**Yang harus disiapkan:**

- Akun **Proton VPN gratis** milikmu sendiri (daftar di [protonvpn.com](https://protonvpn.com) bila belum punya).
- File config WireGuard untuk tiap negara yang mau dipakai, diunduh dari akun Proton-mu sendiri.

**Langkahnya:**

1. Login di [account.protonvpn.com](https://account.protonvpn.com).
2. Buka menu **Downloads** → **WireGuard configuration**.
3. Pilih negara server yang gratis (mis. Amerika, Jepang, Singapura, Belanda), klik **Create**, lalu **Download**. File config akan terunduh ke komputermu.
4. Ganti nama file itu jadi `proton-<kode negara>.conf`, contoh:
   - Amerika → `proton-us.conf`
   - Jepang → `proton-jp.conf`
   - Singapura → `proton-sg.conf`
   - Belanda → `proton-nl.conf`
   - Kanada → `proton-ca.conf`, Swiss → `proton-ch.conf`, Meksiko → `proton-mx.conf`, Norwegia → `proton-no.conf`, Rumania → `proton-ro.conf`, Polandia → `proton-pl.conf`
5. Taruh file-file itu **di folder yang sama dengan `MultiChrome.exe`** (sejajar aplikasi).
6. Di aplikasi, klik tombol **🌐** di akun yang mau memakai Proton, pilih **Proton**, lalu pilih negaranya.
7. Tunggu tersambung, cek indikator IP + negara di kanan atas. Selesai — jalur ini biasanya jauh lebih cepat dari Psiphon.

Ulangi langkah 3–5 untuk negara lain yang mau ditambahkan. Satu file config cukup untuk semua akun yang memilih negara itu.

> ⚠️ **Penting:** file `proton-*.conf` berisi kunci pribadi akun Proton-mu. **Jangan pernah membagikannya** ke siapa pun, jangan diunggah ke GitHub, jangan dikirim ke teman. Siapa pun yang punya file itu bisa memakai akun Proton-mu. Config juga tidak disertakan di repo ini — tiap pengguna mengambil dari akunnya sendiri.

### 3️⃣ Cloudflare WARP — cepat, negara otomatis

**Yang harus disiapkan:** tidak ada. Tidak perlu akun, tidak perlu file.

1. Klik tombol **🌐** di akun yang mau memakai VPN.
2. Pilih **WARP**.
3. Tunggu tersambung. Negaranya dipilih otomatis oleh Cloudflare (biasanya negara terdekat), jadi tidak bisa memilih negara sendiri.

### Ringkasan: pilih yang mana?

| Jalur | Perlu akun? | Perlu file? | Bisa pilih negara? | Kecepatan |
|---|---|---|---|---|
| Psiphon | Tidak | Tidak | ✅ Ya | Terbatas |
| Proton | ✅ Akun Proton gratis | ✅ Config `proton-*.conf` | ✅ Ya | Cepat |
| WARP | Tidak | Tidak | ❌ Otomatis | Cepat |

## 🚀 Cara pakai

1. Ekstrak paket rilis ke folder mana saja, klik dua kali `MultiChrome.exe`. Empat file `.exe` harus tetap satu folder: `MultiChrome.exe`, `psiphon-tunnel-core.exe`, `wireproxy.exe`, `wgcf.exe`.
2. Popup biru *"Windows protected your PC"* itu peringatan biasa aplikasi baru: **More info → Run anyway**, sekali saja.
3. Klik **+ Tambah Chrome**, lalu login akunmu di akun itu. Ulangi untuk akun lain.
4. Klik tombol 🌐 di akun mana pun untuk memilih jalur/negara VPN akun itu.

Update versi baru: ekstrak menimpa folder yang sama, **simpan** folder `ProfilAkun/`, `data.json`, dan `data-akun.txt` — loginmu tetap kebawa.

Panduan lengkap ada di [docs/PANDUAN.txt](docs/PANDUAN.txt).

## 🔐 Keamanan — baca ini

- **Config Proton tidak disertakan di repo ini dan tidak boleh dibagikan.** File `proton-*.conf` berisi kunci pribadi akun Proton-mu. Ambil config dari akunmu sendiri: login [account.protonvpn.com](https://account.protonvpn.com) → Downloads → WireGuard configuration → pilih negara → Create → Download, lalu taruh di folder aplikasi dengan nama `proton-<kode>.conf` (mis. `proton-us.conf`, `proton-jp.conf`).
- Folder `ProfilAkun/` dan `data.json` berisi login semua akunmu — **jangan pernah** mengunggah atau membagikannya. Repo ini bersih dari data tersebut (lihat `.gitignore`).
- Mesin browser memakai WebView2 bawaan Windows (keluarga Chromium, sama seperti Edge) — bukan Chrome asli, jadi ekstensi Chrome tidak ikut. Login Google kadang meminta verifikasi ekstra; itu normal.
- Bila muncul pesan WebView2 belum terpasang, pasang/update Microsoft Edge lalu buka lagi.

## 🛠️ Cara build

Butuh .NET 8 SDK di Windows:

```powershell
cd src
dotnet publish -c Release
```

Hasilnya `MultiChrome.exe` satu file. Mesin VPN pendamping (`psiphon-tunnel-core.exe` dari Psiphon-Labs, `wireproxy.exe`, `wgcf.exe`) adalah binary pihak ketiga — unduh dari rilis resmi masing-masing dan letakkan di samping `MultiChrome.exe`; binary tersebut tidak disimpan di repo ini.

## 📁 Struktur repo

```
src/    kode sumber C# (WinForms + WebView2)
docs/   panduan + gambar contoh antarmuka
```

---

Dibuat oleh **Onin Project** — Nusantara, gelap hijau-teal, aksen emas. 🇮🇩
