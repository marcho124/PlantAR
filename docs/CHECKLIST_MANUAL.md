# Checklist Langkah Manual (Sebelum Presentasi 8 Desember 2026)

Langkah di bawah ini wajib diperiksa/diselesaikan oleh tim secara berurutan.

## 1. Jalankan Setup & Build Scene Vuforia di Unity Editor
- [ ] Buka proyek di Unity `2022.3.62f3` dan pastikan tidak ada error di **Console**.
- [ ] Jalankan menu **`Tools > Plant AR > Setup Android Settings`** (otomatis mengisi Vuforia License Key di `Assets/Resources/VuforiaConfiguration.asset` dan menonaktifkan `ARCore Loader` di XR Plug-in Management agar tidak bentrok dengan Vuforia).
- [ ] Jalankan menu **`Tools > Plant AR > Build Scenes`** untuk membangun ulang `Menu.unity`, `AR.unity` (berisi `ARCamera` dan 10 `ImageTarget` dari database `ARProject`), serta `Credits.unity`.
- [ ] Uji di Inspector salah satu `ImageTarget_*` di `AR.unity` bahwa **Database** terpilih `ARProject` dan **Image Target** sesuai nama tanamannya (`bambu`, `buah_naga`, dst.).

## 2. Verifikasi & Lengkapi Konten Edukasi (`Assets/Data/`)
- [ ] Buka seluruh 10 aset `PlantData_*.asset` di folder `Assets/Data/`.
- [ ] Ganti semua teks bertanda `TODO: verifikasi dengan sumber` pada field `namaIlmiah`, `ringkasan`, `kebutuhanTumbuh`, dan `faktaSDGs`.

## 3. Periksa Visual & Skala Prefab Tanaman (`Assets/Prefabs/`)
- [ ] Uji deteksi marker di **Play Mode** (memakai webcam laptop/PC) atau di HP untuk memastikan model muncul tegak di atas kartu dan material tampil normal.
- [ ] Uji pergantian tahap 1–4 pada `mangga.prefab` (3 tahap + fallback skala `0.25, 0.5, 0.8, 1.0`).

## 4. Tambahkan Audio Buatan Tim (Opsional)
- [ ] Masukkan file audio musik latar dan efek tombol buatan sendiri ke `Assets/Audio/`.
- [ ] Buka `Assets/Prefabs/AudioManager.prefab` dan isi slot `Background Music` serta `Button Click Sfx`.

## 5. Perbarui `CREDITS.md` Jika Ada Tambahan Aset Eksternal
- [ ] Cek `Assets/Credits/CREDITS.md` (sudah mencatat Vuforia Engine `11.4.4`). Jika menambah aset lain, lengkapi tabel lalu jalankan ulang `Tools > Plant AR > Build Scenes`.

## 6. Cetak Kartu Marker Fisik (`Assets/Markers/`) & Uji di HP
- [ ] Cetak ke-10 file PNG di `Assets/Markers/` dengan **lebar fisik 10 cm × 10 cm** (`0.1 m` sesuai ukuran di database `ARProject.xml`) di kertas matte.
- [ ] Pastikan modul **Android Build Support (SDK, NDK, JDK)** terpasang di Unity Hub, lalu jalankan **`Tools > Plant AR > Build APK`** (`Builds/PlantAR.apk`).
- [ ] Instal di HP Android, izinkan akses kamera, dan catat hasil pengujian di `docs/PENGUJIAN.md`.
