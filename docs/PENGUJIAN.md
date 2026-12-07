# Dokumentasi Pengujian Aplikasi Plant AR

Catat seluruh hasil pengujian langsung pada perangkat Android asli sebelum presentasi.

## 1. Informasi Perangkat Uji
- **Model HP:** *(isi saat uji)*
- **Versi Android:** *(isi saat uji)*
- **Status Google Play Services for AR:** *(Terpasang / Versi ...)*
- **Ukuran Cetak Marker Fisik:** `10 cm × 10 cm` (`0.1 m`)
- **Tanggal Uji:** *(isi saat uji)*

---

## 2. Tabel Uji 10 Marker Tanaman

| No | ID Marker | Nama Tanaman | Terdeteksi (Ya/Tidak) | Waktu Deteksi (detik) | Jarak Uji (cm) | Kondisi Pencahayaan | Model & 4 Tahap Tampil Normal | Catatan |
|----|-----------|--------------|-----------------------|-----------------------|----------------|---------------------|------------------------------|---------|
| 1 | `bambu` | Bambu | | | | | | |
| 2 | `buah_naga` | Buah Naga | | | | | | |
| 3 | `durian` | Durian | | | | | | |
| 4 | `kakao` | Kakao | | | | | | |
| 5 | `kopi` | Kopi | | | | | | |
| 6 | `mangga` | Mangga | | | | | | *(3 tahap + fallback skala)* |
| 7 | `pepaya` | Pepaya | | | | | | |
| 8 | `pisang` | Pisang | | | | | | |
| 9 | `cabai` | Cabai (Rica) | | | | | | |
| 10 | `sawit` | Kelapa Sawit | | | | | | |

---

## 3. Tabel Uji Fitur Aplikasi

| No | Skenario Uji | Hasil yang Diharapkan | Status (Lulus/Gagal) | Catatan |
|----|--------------|-----------------------|----------------------|---------|
| 1 | Navigasi `Menu` → `Mulai AR` → `Kembali ke Menu` | Perpindahan scene lancar tanpa freeze/crash | | |
| 2 | Navigasi `Menu` → `Credits` → `Kembali ke Menu` | Daftar credits tampil terbaca dan kembali ke Menu | | |
| 3 | Tombol `Keluar` di Menu | Aplikasi tertutup normal | | |
| 4 | Kondisi tanpa marker | Panel info tersembunyi; teks *"Arahkan kamera ke kartu tanaman"* tampil | | |
| 5 | Arahkan kamera ke 1 marker | Model 3D muncul tepat di atas marker; `InfoPanel` & lencana SDGs muncul | | |
| 6 | Tekan `Tahap Berikutnya` / `Tahap Sebelumnya` | Model berubah 4 tahap berurutan dan label tahap terbarui | | |
| 7 | Pindah dari marker A ke marker B | Model & panel info berganti ke tanaman B tanpa tumpang tindih | | |
| 8 | Jauhkan marker dari kamera | Model menghilang, panel info otomatis tersembunyi, petunjuk scan muncul kembali | | |
| 9 | Responsivitas UI layar HP portrait | Tombol besar mudah disentuh, tidak ada teks terpotong/overlap | | |
| 10 | Audio (jika diisi tim) | Musik latar & efek klik tombol berbunyi wajar | | |
