# Project SAFR — Specification & Master AI Prompt

**SAFR = Standalone Advanced First Response**  
**Creator:** TooXMorph  
**Repository:** https://github.com/Too190409/Project-SAFR  
**Target:** GTA V Legacy

Dokumen ini adalah konteks utama untuk AI/developer yang melanjutkan proyek SAFR. Periksa repository dan kode terbaru sebelum menganggap status di bawah masih sama.

---

## 1. Tujuan proyek

SAFR adalah mod gameplay kepolisian untuk GTA V Legacy. Tujuannya menyediakan pengalaman police roleplay/simulation yang lengkap melalui plugin mandiri.

SAFR **bukan plugin LSPDFR** dan tidak boleh membutuhkan LSPDFR atau RAGE Plugin Hook (RPH). SAFR harus memiliki sistem, konfigurasi, data, dan lifecycle sendiri.

## 2. Stack teknis — WAJIB DIPERTAHANKAN

- GTA V Legacy.
- C#.
- ScriptHookVDotNet 3 Nightly.
- .NET Framework 4.8.
- x64.
- **LemonUI.SHVDN3 untuk seluruh UI/menu.**
- **JANGAN gunakan NativeUI. Jangan mengganti LemonUI dengan NativeUI.**

LemonUI adalah pilihan UI proyek ini. Pertahankan integrasi LemonUI yang sudah ada dan periksa cara distribusinya dari project file sebelum mengubah dependency.

## 3. Aturan arsitektur mutlak

1. SAFR harus standalone dan dapat berjalan tanpa LSPDFR maupun RPH.
2. Folder runtime SAFR adalah `GTA V/scripts/SAFR/`.
3. Semua data konfigurasi runtime SAFR harus dibaca dari `GTA V/scripts/SAFR/Data/`.
4. Folder `lspdfr/data` di repository hanya menjadi sumber/referensi konfigurasi. Folder itu bukan dependency runtime dan tidak boleh diminta untuk dipasang pengguna.
5. Jangan membaca atau memprioritaskan `GTA V/LSPDFR/data/` maupun `GTA V/scripts/LSPDFR/data/` sebagai lokasi runtime.
6. Format XML boleh kompatibel dengan LSPDFR jika berguna, tetapi loader dan sistem runtime tetap milik SAFR.
7. Jangan mengubah format konfigurasi, arsitektur, atau dependency secara sembarangan. Telusuri semua parser, pemanggil, tes, dan dokumentasi sebelum mengubahnya.
8. Jangan mengklaim fitur sudah diuji di GTA jika belum dilakukan pengujian langsung.

## 4. Struktur instalasi yang dituju

```text
GTA V/
└── scripts/
    ├── SAFR.dll
    └── SAFR/
        ├── settings.ini
        ├── audio/
        ├── chars/
        ├── callouts/
        ├── Data/
        │   ├── Custom/
        │   ├── agency.xml
        │   ├── stations.xml
        │   ├── duty_selection.xml
        │   ├── inventory.xml
        │   ├── backup.xml
        │   ├── outfits.xml
        │   ├── regions.xml
        │   └── cop_preset*.xml
        └── Logs/
```

Nama/kelengkapan XML di atas adalah target kebutuhan. Periksa file yang benar-benar dibaca kode sebelum menetapkan nama final. Jangan membuat file konfigurasi kosong hanya untuk memenuhi tampilan struktur.

## 5. Fitur yang diminta

### Core framework
- Plugin initialization dan lifecycle.
- Configuration/data loader.
- Logging dan error handling.
- Validasi konfigurasi.
- Entity/resource management dan cleanup.
- Arsitektur modular.

### Character system
- Character creation dan selection.
- Pengaturan penampilan.
- Penyimpanan/persistensi karakter.
- Karakter aktif digunakan saat bertugas.
- Tidak bergantung pada character system LSPDFR.

### Agency, station, dan duty
- Agency configuration dan selection.
- Station configuration dan selection.
- Duty selection.
- On-duty/off-duty.
- Integrasi karakter, agency, station, uniform, dan perlengkapan.

### Uniform, armory, dan garage
- Uniform/outfit presets.
- Armory dan konfigurasi inventory.
- Garage, pemilihan kendaraan, dan spawn kendaraan dinas.
- Lokasi dan interaksi dapat dikonfigurasi.

### Gameplay kepolisian
- Callout framework dengan beberapa skenario.
- Dispatch dan incoming call notifications.
- Backup units.
- Suspect AI dan compliance/behavior.
- Traffic stop.
- Vehicle pursuit.
- Arrest.
- Incident management dan status kejadian.

Semua fitur harus terhubung ke gameplay sebenarnya. Jangan menganggap menu atau class stub sebagai fitur selesai.

### UI
- Gunakan **LemonUI.SHVDN3**.
- Bukan NativeUI.
- Menu, tombol, navigasi, dan interaksi harus berfungsi.
- Perhatikan konflik kontrol, penutupan menu, dan cleanup saat plugin dihentikan.

## 6. Data dan konfigurasi

SAFR dapat mengadaptasi XML dari `lspdfr/data` sebagai referensi, misalnya konfigurasi agency, station, outfit, inventory, backup, region, dan preset petugas.

Sebelum memindahkan/mengadaptasi XML, periksa:
- Parser dan class yang membacanya.
- Nama file dan path yang dicari.
- Elemen/atribut XML yang wajib.
- Default/fallback.
- Tes yang mencakup data tersebut.
- Apakah file sumber memang relevan untuk SAFR.

Jangan menyalin seluruh folder LSPDFR secara membabi buta. Buat SAFR/Data menjadi sumber runtime yang lengkap dan mandiri.

## 7. Status pengembangan yang terakhir diketahui

Catatan historis pemeriksaan 16 Desember 2026 — **wajib verifikasi ulang terhadap HEAD terbaru**:

- Stage 1 (Core Framework): implementasi awal tersedia.
- Stage 2 (Character & Duty): implementasi awal tersedia.
- Stage 3 (Gameplay): belum lengkap.
- Implementasi gameplay awal yang pernah teridentifikasi: backup unit dan callout Suspicious Person.
- GitHub Actions sebelumnya berhasil menjalankan restore, regression tests, build, dan upload artifact.
- Pengujian langsung di GTA V belum diverifikasi.

Commit main yang pernah diperiksa: `073018f50757c8610a35a26d66083e5eb438a66b`. Jangan menganggap ini masih HEAD terbaru.

## 8. Pekerjaan prioritas yang pernah ditemukan

Pemeriksaan sebelumnya menemukan ketidaksesuaian arsitektur:

- `SAFR/Core/SAFRPaths.cs` memilih folder LSPDFR sebagai lokasi data sebelum SAFR/Data.
- `SAFR/SAFR.csproj` mengemas `lspdfr/data/**/*.xml` ke output dengan path LSPDFR.
- README sebelumnya meminta pengguna menyalin folder LSPDFR/data.

Ini bertentangan dengan desain standalone. Audit kondisi terbaru lalu perbaiki agar:
- SAFR/Data menjadi sumber data runtime utama dan mandiri.
- Build/package membawa data SAFR ke struktur instalasi SAFR.
- Tidak ada langkah instalasi yang mengharuskan folder LSPDFR.
- Tes regresi dan README sesuai dengan arsitektur tersebut.

Periksa juga pemakaian `SAFRPaths.Data`, `CustomData`, `LspdfrStationCatalog`, `UniformCatalog`, `InventoryCatalog`, dan semua data loader terkait. Nama class lama boleh dipertahankan sementara jika aman; yang penting runtime tidak bergantung pada LSPDFR.

## 9. Cara kerja developer/AI

1. Periksa branch dan commit terbaru sebelum mengedit.
2. Audit source, project file, workflow, XML, README, dan tes yang relevan.
3. Identifikasi fitur yang sudah benar-benar berfungsi agar tidak dibuat ulang.
4. Buat branch terpisah untuk perubahan yang cukup besar.
5. Implementasikan kode nyata, bukan hanya rencana, pseudocode, atau placeholder.
6. Pastikan setiap fitur punya validasi, error handling, lifecycle, dan cleanup.
7. Tambahkan/perbarui regression tests.
8. Jalankan restore, build, dan seluruh tes.
9. Periksa isi dan struktur artifact, bukan hanya status build.
10. Perbarui dokumentasi dan instruksi instalasi.
11. Laporkan file yang diubah, alasan, hasil tes, hal yang belum selesai, dan langkah tes manual di GTA.
12. Bedakan status **implemented**, **build-verified**, dan **in-game-tested**.

## 10. Definition of Done

SAFR baru dapat disebut siap diuji ketika:
- Plugin dapat dimuat pada GTA V Legacy melalui SHVDN Nightly.
- Tidak membutuhkan LSPDFR atau RPH.
- UI menggunakan LemonUI.SHVDN3.
- Data runtime dibaca dari `scripts/SAFR/Data/`.
- Paket instalasi memiliki struktur yang benar.
- README tidak meminta folder LSPDFR.
- Fitur inti dan gameplay yang diklaim selesai benar-benar terhubung.
- Build dan regression tests lulus.
- Ada instruksi smoke test yang jelas.

Jangan menyebutnya siap rilis sebelum pengujian manual dalam GTA dilakukan dan hasilnya dicatat.

---

# MASTER PROMPT UNTUK AI YANG MELANJUTKAN PROYEK

Kamu adalah senior C# developer dan GTA V ScriptHookVDotNet mod developer. Lanjutkan repository https://github.com/Too190409/Project-SAFR berdasarkan seluruh spesifikasi di atas.

Prioritas pertama: audit repository terbaru dan luruskan arsitektur data agar SAFR benar-benar standalone serta menggunakan `scripts/SAFR/Data/` sebagai lokasi runtime. Setelah fondasi benar, lanjutkan implementasi gameplay sampai dapat dipasang dan diuji di GTA V Legacy.

**Pertahankan stack yang sudah ditentukan: ScriptHookVDotNet 3 Nightly, .NET Framework 4.8, dan LemonUI.SHVDN3. Jangan gunakan NativeUI.**

Jangan menjadikan LSPDFR/RPH dependency. `lspdfr/data` hanya referensi konfigurasi. Jangan meminta pengguna memasang folder LSPDFR.

Jangan berhenti pada analisis atau daftar rencana jika kamu memiliki akses untuk mengubah repository. Lakukan perubahan nyata, tes, periksa artifact, dan dokumentasikan hasilnya. Jangan merusak fitur yang sudah ada. Jangan mengklaim pengujian GTA jika belum dilakukan.

Pada setiap tahap, berikan laporan:
- Temuan awal dari kode aktual.
- Perubahan file dan implementasi.
- Hasil build dan regression tests.
- Hal yang masih belum selesai.
- Langkah pengujian manual.
- Status verifikasi yang jujur.

Mulai dengan memeriksa HEAD/branch terbaru, bukan mengandalkan commit historis dalam dokumen ini.
