# Project Studio

**Project Studio** adalah aplikasi editor 3D berbasis Windows yang sedang dikembangkan sebagai fondasi sebuah game engine.

Project Studio berfokus pada pengelolaan proyek, pengeditan scene 3D, manipulasi objek, dan workflow pengembangan game.

---

## Daftar Isi

1. Tentang Project Studio
2. Fitur Saat Ini
3. Persyaratan Sistem
4. Mengunduh dan Menjalankan Aplikasi
5. Tutorial Project Manager
6. Tutorial Editor 3D
7. Tutorial Transform Tools
8. Tutorial Inspector
9. Build dari Source Code
10. Struktur Proyek
11. Roadmap
12. Kontribusi

---

## 1. Tentang Project Studio

Project Studio dikembangkan menggunakan:

- C#
- .NET 10
- Windows Presentation Foundation (WPF)
- WPF 3D (Viewport3D)

Tujuan pengembangan adalah membangun editor game engine 3D dengan viewport, Scene Hierarchy, Inspector, File Explorer, dan berbagai alat manipulasi objek.

Project Studio masih dalam tahap pengembangan. Tidak semua fitur game engine sudah tersedia.

## 2. Fitur Saat Ini

### Project Manager

- Halaman Beranda.
- Membuat proyek baru.
- Membuka proyek yang sudah ada.
- Menampilkan proyek terakhir dibuka.
- Menampilkan semua proyek.
- Mencari proyek.
- Mengurutkan proyek berdasarkan nama.
- Mengurutkan proyek berdasarkan waktu terakhir dibuka.
- Memuat ulang daftar proyek.
- Menyimpan riwayat proyek.

### 3D Editor

- 3D Viewport.
- Perspective Camera.
- Ambient dan Directional Lighting.
- Grid lantai dan sumbu koordinat.
- Objek Cube.
- Scene Hierarchy.
- Pemilihan objek melalui viewport.
- Inspector.
- File Explorer panel.
- Output / Console.

### Transform Tools

- Move Gizmo.
- Rotate Gizmo.
- Scale Gizmo.
- Shortcut W, E, dan R.
- Manipulasi objek dengan mouse.
- Uniform Scale menggunakan Shift.
- Reset Transform.
- Reset Camera.

### Editable Inspector

- Position X, Y, Z.
- Rotation X, Y, Z.
- Scale X, Y, Z.
- Menerapkan perubahan dengan Enter atau berpindah fokus dari kolom input.

## 3. Persyaratan Sistem

### Untuk menjalankan aplikasi

- Windows 10 atau Windows 11 64-bit.
- File aplikasi Project Studio hasil build Windows.

### Untuk mengembangkan source code

- .NET 10 SDK.
- Visual Studio 2022 atau editor kode yang mendukung C#.
- Workload .NET desktop development jika menggunakan Visual Studio.
- Git.

## 4. Mengunduh dan Menjalankan Aplikasi

Repository resmi:

https://github.com/mhmmdyafirmd-bit/my_frist_website

Untuk mendapatkan aplikasi Windows:

1. Buka repository GitHub.
2. Masuk ke tab Actions.
3. Pilih workflow Build Project Studio Windows.
4. Buka hasil workflow yang berhasil.
5. Cari bagian Artifacts.
6. Download artifact Windows.
7. Ekstrak file ZIP.
8. Jalankan ProjectStudio.exe.

Jika workflow masih berjalan, tunggu sampai proses build selesai.

## 5. Tutorial Project Manager

### 5.1 Mengenal halaman utama

Halaman utama menyediakan menu:

| Menu | Fungsi |
|---|---|
| Beranda | Kembali ke halaman utama |
| Proyek Baru | Membuat proyek baru |
| Buka Proyek | Membuka proyek yang sudah ada |
| Semua Proyek | Melihat daftar proyek |

Halaman Beranda juga menampilkan bagian proyek terakhir dibuka.

### 5.2 Membuat proyek baru

1. Jalankan Project Studio.
2. Klik Proyek Baru.
3. Masukkan nama proyek.
4. Tentukan lokasi penyimpanan.
5. Klik Pilih Folder jika ingin memilih folder melalui dialog.
6. Klik Buat Proyek.
7. Tunggu sampai proyek dibuat dan editor dibuka.

Setiap proyek menggunakan file project.json untuk menyimpan informasi dasar proyek.

Contoh struktur:

    NamaProyek/
    └── project.json

### 5.3 Membuka proyek

1. Klik Buka Proyek.
2. Pilih folder proyek yang memiliki file project.json.
3. Buka proyek tersebut.

### 5.4 Mengelola semua proyek

1. Klik Semua Proyek.
2. Gunakan kolom pencarian untuk menemukan proyek.
3. Gunakan pilihan pengurutan untuk mengurutkan daftar.
4. Klik Muat Ulang untuk memperbarui daftar proyek.

Pilihan pengurutan:

- Nama (A-Z).
- Terakhir Dibuka.

### 5.5 Lokasi data riwayat proyek

Project Manager menyimpan data riwayat di:

    %APPDATA%\\ProjectStudio\\
    ├── recent-projects.json
    └── all-projects.json


---

## 6. Tutorial Editor 3D

### 6.1 Mengenal tampilan editor

Editor 3D memiliki beberapa panel utama:

| Panel | Fungsi |
|---|---|
| Scene Hierarchy | Menampilkan daftar objek dalam scene |
| File Explorer | Panel untuk menjelajahi file proyek |
| 3D Viewport | Area untuk melihat dan mengedit objek 3D |
| Inspector | Menampilkan dan mengubah properti objek |
| Output / Console | Area keluaran dan pesan editor |

### 6.2 Scene Hierarchy

Scene Hierarchy menampilkan objek yang terdapat dalam scene.

Objek awal yang tersedia:

- Cube
- Camera
- Directional Light

Klik objek pada Scene Hierarchy untuk memilihnya. Objek Cube juga dapat dipilih dengan mengekliknya di 3D Viewport.

Objek yang dipilih akan ditampilkan pada Inspector.

### 6.3 Mengendalikan kamera viewport

Gunakan kontrol mouse berikut:

- Klik dan tahan tombol kiri mouse, lalu geser untuk memutar pandangan kamera.
- Klik dan tahan tombol tengah mouse, lalu geser untuk menggeser pandangan kamera.
- Gulir roda mouse untuk memperbesar atau memperkecil tampilan.

Klik Reset Camera untuk mengembalikan posisi kamera viewport ke pengaturan awal.

---

## 7. Tutorial Transform Tools

Transform Tools digunakan untuk memanipulasi objek 3D.

Project Studio menyediakan tiga alat:

| Alat | Shortcut | Fungsi |
|---|---|---|
| Move | W | Memindahkan objek |
| Rotate | E | Memutar objek |
| Scale | R | Mengubah ukuran objek |

Pilih alat melalui tombol Move, Rotate, atau Scale di bagian 3D Viewport.

### 7.1 Move Tool

1. Pilih objek Cube.
2. Tekan W atau klik Move.
3. Pilih salah satu sumbu pada gizmo.
4. Klik dan tahan handle sumbu tersebut.
5. Geser mouse untuk memindahkan objek.

Sumbu menggunakan warna:

- Merah: X.
- Hijau: Y.
- Biru: Z.

### 7.2 Rotate Tool

1. Pilih objek Cube.
2. Tekan E atau klik Rotate.
3. Klik dan tahan salah satu cincin rotasi.
4. Geser mouse untuk memutar objek pada sumbu yang dipilih.

Warna cincin menunjukkan sumbu rotasi X, Y, dan Z.

### 7.3 Scale Tool

1. Pilih objek Cube.
2. Tekan R atau klik Scale.
3. Klik dan tahan handle sumbu.
4. Geser mouse untuk mengubah ukuran objek pada sumbu tersebut.

### 7.4 Uniform Scale

Untuk mengubah ukuran objek secara proporsional:

1. Pilih Scale Tool.
2. Tahan tombol Shift pada keyboard.
3. Klik dan tahan salah satu handle Scale Gizmo.
4. Geser mouse.

Perubahan ukuran diterapkan secara proporsional pada ketiga sumbu.

### 7.5 Reset Transform

Klik Reset Transform untuk mengembalikan transformasi objek Cube ke nilai awal:

- Position: 0, 0, 0.
- Rotation: 0, 0, 0.
- Scale: 1, 1, 1.

---

## 8. Tutorial Inspector

Inspector digunakan untuk melihat dan mengubah nilai transformasi objek yang dipilih.

### 8.1 Position

Position mengatur posisi objek pada tiga sumbu:

- X: posisi horizontal.
- Y: posisi vertikal.
- Z: posisi kedalaman.

### 8.2 Rotation

Rotation mengatur rotasi objek pada tiga sumbu:

- X: rotasi sumbu X.
- Y: rotasi sumbu Y.
- Z: rotasi sumbu Z.

Nilai rotasi ditampilkan dalam derajat.

### 8.3 Scale

Scale mengatur ukuran objek:

- X: skala sumbu X.
- Y: skala sumbu Y.
- Z: skala sumbu Z.

### 8.4 Mengubah nilai melalui Inspector

1. Pilih objek Cube.
2. Buka bagian Transform pada Inspector.
3. Klik kolom nilai yang ingin diubah.
4. Masukkan angka baru.
5. Tekan Enter atau pindahkan fokus dari kolom input untuk menerapkan perubahan.

Perubahan nilai Inspector akan diterapkan pada objek di viewport.

### 8.5 Mengembalikan transformasi

Klik Reset Transform untuk mengembalikan Position, Rotation, dan Scale Cube ke nilai awal.

Catatan: Inspector saat ini berfokus pada objek Cube. Dukungan pengeditan properti untuk objek lain masih dalam pengembangan.


---

## 9. Build dari Source Code

### 9.1 Persyaratan

Pastikan perangkat pengembangan sudah memiliki:

- Git.
- .NET 10 SDK.
- Visual Studio 2022 atau editor yang mendukung C#.

Project Studio menggunakan WPF dan ditujukan untuk Windows.

### 9.2 Clone repository

Jalankan perintah:

    git clone https://github.com/mhmmdyafirmd-bit/my_frist_website.git

Masuk ke folder repository:

    cd my_frist_website/ProjectStudio

Jika folder ProjectStudio sudah tersedia, langsung masuk ke folder tersebut.

### 9.3 Build aplikasi

Jalankan:

    dotnet build

Jika build berhasil, hasil kompilasi tersedia di:

    bin/Debug/net10.0-windows/

Catatan: Build WPF dapat dilakukan dari Codespaces Linux dengan konfigurasi Windows targeting. Namun, aplikasi WPF tidak dapat dijalankan langsung di lingkungan Linux Codespaces. Gunakan Windows untuk menjalankan dan menguji antarmuka aplikasi.

### 9.4 Build Windows melalui GitHub Actions

Repository menyediakan workflow untuk membangun aplikasi Windows.

1. Push perubahan source code ke branch main.
2. Buka repository GitHub.
3. Pilih tab Actions.
4. Pilih workflow Build Project Studio Windows.
5. Tunggu sampai workflow selesai.
6. Buka hasil workflow yang berhasil.
7. Download artifact Windows.
8. Ekstrak ZIP.
9. Jalankan ProjectStudio.exe di Windows.

---

## 10. Struktur Proyek

Beberapa file utama dalam pengembangan Project Studio:

| File | Keterangan |
|---|---|
| MainWindow.xaml | Tampilan utama Project Manager |
| MainWindow.xaml.cs | Logika halaman utama |
| NewProjectWindow.xaml | Tampilan pembuatan proyek baru |
| NewProjectWindow.xaml.cs | Logika pembuatan proyek |
| ProjectManager.cs | Pengelolaan informasi dan daftar proyek |
| EditorView.xaml | Tampilan editor 3D |
| EditorView.xaml.cs | Logika viewport, kamera, gizmo, dan Inspector |
| ProjectStudio.csproj | Konfigurasi proyek .NET dan WPF |

Nama atau susunan file dapat berubah seiring perkembangan proyek.

---

## 11. Roadmap Pengembangan

Project Studio masih terus dikembangkan. Berikut beberapa target pengembangan selanjutnya.

### Fondasi Editor

- [x] Project Manager.
- [x] Membuat dan membuka proyek.
- [x] 3D Viewport dasar.
- [x] Scene Hierarchy dasar.
- [x] Pemilihan objek.
- [x] Move Gizmo.
- [x] Rotate Gizmo.
- [x] Scale Gizmo.
- [x] Editable Transform Inspector.
- [x] Reset Transform dan Reset Camera.

### Fitur yang direncanakan

- [ ] Sistem penyimpanan dan pemuatan scene.
- [ ] Menambah dan menghapus objek 3D.
- [ ] Duplikasi objek.
- [ ] Sistem Asset Browser yang lengkap.
- [ ] Import model 3D.
- [ ] Material Editor.
- [ ] Sistem pencahayaan lanjutan.
- [ ] Kamera scene yang lebih lengkap.
- [ ] Physics System.
- [ ] Rigidbody dan Collider.
- [ ] Play Mode.
- [ ] Debugger dan Console yang lebih lengkap.
- [ ] Sistem scripting untuk gameplay.

Daftar ini merupakan rencana pengembangan, bukan daftar fitur yang sudah tersedia.

---

## 12. Kontribusi

Project Studio masih dalam tahap pengembangan. Kontribusi, laporan bug, dan saran pengembangan sangat dihargai.

Jika ingin berkontribusi:

1. Fork repository.
2. Buat branch baru untuk perubahan.
3. Lakukan perubahan source code.
4. Jalankan build untuk memeriksa kesalahan.
5. Ajukan Pull Request.

Repository:

https://github.com/mhmmdyafirmd-bit/my_frist_website

---

**Project Studio** — 3D Game Engine Editor in Development.


---

## 13. Sistem Penyimpanan FlatBuffers

Project Studio menggunakan FlatBuffers untuk menyimpan metadata proyek dan daftar proyek dalam format biner.

### 13.1 File Penyimpanan

| File | Fungsi |
|---|---|
| `project.dat` | Metadata proyek |
| `recent-projects.dat` | Daftar proyek terbaru |
| `all-projects.dat` | Daftar seluruh proyek |

### 13.2 Schema

Schema berada di direktori `Schemas/`:

- `ProjectInfo.fbs`
- `ProjectList.fbs`

Kode C# hasil generator berada di `Generated/Schemas/ProjectStudio/Data/`.

### 13.3 Generate Kode C#

Persyaratan:

- .NET SDK sesuai target proyek.
- FlatBuffers Compiler versi 2.0.8.
- Google.FlatBuffers NuGet versi 25.2.10.

Untuk membuat ulang kode C# dari schema, jalankan perintah berikut dari direktori utama repository:

`./Tools/generate-flatbuffers.sh`

Generator membuat kode C# dan menerapkan penyesuaian kompatibilitas runtime.

### 13.4 Kompatibilitas JSON

Project Studio tetap mendukung metadata proyek lama dalam format `project.json`.

Ketika proyek lama dibuka, aplikasi dapat membaca JSON dan membuat `project.dat` sebagai format baru. File JSON lama tetap dipertahankan selama proses migrasi.
