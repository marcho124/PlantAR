# Plant AR — Aplikasi AR Edukasi Pertumbuhan Tanaman Berbasis SDGs

Aplikasi Android Augmented Reality (image tracking menggunakan **Vuforia Engine 11.4.4**) untuk menampilkan 4 tahap pertumbuhan tanaman (`Bibit`, `Tumbuh`, `Dewasa`, `Berbuah`) beserta panel informasi edukasi dan keterkaitan SDGs.

## Spesifikasi Proyek & Paket
- **Unity Version:** `2022.3.62f3`
- **Render Pipeline:** Built-in Render Pipeline
- **Platform Target:** Android (`IL2CPP`, `ARM64`, `Minimum API Level 29`, `OpenGLES3` saja, orientasi `Portrait`)
- **Paket Utama:**
  - `com.ptc.vuforia.engine` `11.4.4` (AR Image Target tracking)
  - `com.unity.textmeshpro` `3.0.9`
  - `com.unity.inputsystem` `1.14.0`

## Struktur Folder Utama
- `aset3DAR/` — 10 file `.blend` asli buatan tim (tidak dimodifikasi).
- `Assets/Models/` — 10 file `.fbx` hasil ekspor dari Blender.
- `Assets/Prefabs/` — Prefab 10 tanaman dengan `GrowthStageController` dan `AudioManager.prefab`.
- `Assets/Markers/` — 10 gambar marker prosedural `1024x1024` PNG.
- `Assets/StreamingAssets/Vuforia/` — Database target Vuforia (`ARProject.dat`, `ARProject.xml`).
- `Assets/Data/` — 10 aset `ScriptableObject` `PlantData`.
- `Assets/Scripts/` — Skrip runtime (`PlantData`, `VuforiaPlantTargetHandler`, `GrowthStageController`, `PlantInfoPanel`, `PlantUIBridge`, `SceneFlow`, `AudioManager`).
- `Assets/Scripts/Editor/` — Menu otomatisasi `Tools/Plant AR/*`.
- `Assets/Scenes/` — `Menu.unity`, `AR.unity`, `Credits.unity`.
- `Assets/Credits/CREDITS.md` — Catatan lisensi dan sumber aset (ditampilkan di scene `Credits`).
- `tools/` — Skrip ekspor Blender (`export_blend_to_fbx.py`, `export_blend_to_fbx.ps1`) dan generator marker (`generate_markers.py`).

## Cara Membuka Proyek
1. Buka **Unity Hub** dan pastikan modul **Android Build Support** (Android SDK & NDK Tools, OpenJDK) terpasang untuk Unity `2022.3.62f3`.
2. Klik **Add** dan arahkan ke folder proyek ini (`c:\UnityProject\AR Project`).
3. Buka proyek dengan Unity `2022.3.62f3`.

## Cara Build & Menjalankan
1. Di Unity Editor, jalankan menu:
   - `Tools > Plant AR > Setup Android Settings` (mengatur Android `IL2CPP` + `ARM64` + `OpenGLES3`, menonaktifkan ARCore XR Loader, dan mengisi Vuforia License Key).
   - `Tools > Plant AR > Build Scenes` (membangun `Menu.unity`, `AR.unity` dengan Vuforia `ARCamera` + 10 `ImageTarget`, serta `Credits.unity`).
   - `Tools > Plant AR > Build APK` (membuild `Builds/PlantAR.apk`).
2. Anda juga bisa menguji langsung deteksi marker di **Play Mode Unity Editor** memakai webcam laptop melalui Vuforia, lalu menginstal `Builds/PlantAR.apk` ke HP Android untuk uji akhir.
