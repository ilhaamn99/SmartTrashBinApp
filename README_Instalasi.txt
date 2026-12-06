╔══════════════════════════════════════════════════════════════════════════════╗
║                 PANDUAN INSTALASI SMARTTRASHBINAPP v1.0                       ║
╚══════════════════════════════════════════════════════════════════════════════╝

PERSYARATAN SISTEM:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
✓ Windows 7 / 8 / 10 / 11 (32-bit atau 64-bit)
✓ .NET Framework 4.7.2 atau lebih tinggi
✓ SQL Server 2016 / 2019 / 2022 (Express, Standard, atau Enterprise)
✓ RAM minimal: 2 GB
✓ Disk Space minimal: 500 MB


TAHAP 1: PERSIAPAN DATABASE
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

1. Pastikan SQL Server sudah terinstal dan berjalan
   - Buka SQL Server Management Studio (SSMS)
   - Verifikasi koneksi ke server lokal (biasanya: .\SQLSERVER2016 atau localhost)

2. Jalankan script database:
   - Buka folder instalasi SmartTrashBinApp
   - Temukan file: SmartTrashBin_DB.sql
   - Buka SSMS → File → Open → Pilih SmartTrashBin_DB.sql
   - Klik tombol Execute (atau tekan F5)
   - Tunggu hingga proses selesai (pesan hijau: Command(s) completed successfully)

3. Verifikasi database berhasil dibuat:
   - Di SSMS, tekan F5 untuk refresh Object Explorer
   - Cek folder Databases → Seharusnya ada "SmartTrashBinDB"
   - Expand SmartTrashBinDB → Tables → Seharusnya ada 3 tabel:
	 * dbo.TempatSampah
	 * dbo.Pembacaan
	 * dbo.User


TAHAP 2: KONFIGURASI CONNECTION STRING (OPSIONAL)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

Jika SQL Server terinstall dengan nama instance yang berbeda dari default:

1. Buka folder instalasi SmartTrashBinApp
2. Temukan file: SmartTrashBinApp.exe.config (atau App.config di folder source)
3. Edit dengan text editor (Notepad, VS Code, dll)
4. Cari section: <connectionStrings>
5. Ubah nilai Server sesuai nama instance SQL Server Anda:

   CONTOH UNTUK BERBAGAI KONFIGURASI:

   • Default (SQL Server 2016):
	 Server=.\SQLSERVER2016

   • SQL Server Express:
	 Server=.\SQLEXPRESS

   • Named instance:
	 Server=LAPTOP-ABC123\SQLINSTANCE

   • Remote server:
	 Server=192.168.1.100,1433

6. Simpan file
7. Jalankan aplikasi


TAHAP 3: MENJALANKAN APLIKASI
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

1. Double-click SmartTrashBinApp.exe
2. Layar login akan muncul
3. Masukkan credential sesuai role:

   AKUN ADMIN (Full Access):
   ┌─────────────────────────┐
   │ Username: admin         │
   │ Password: admin123      │
   └─────────────────────────┘

   Hak akses Admin:
   • Lihat Monitoring
   • Jalankan Simulasi Sensor
   • Hapus Riwayat Pembacaan
   • Kelola Data Tempat Sampah (Tambah/Edit/Hapus)
   • Lihat Laporan & Ekspor PDF/CSV


   AKUN OPERATOR (Limited Access):
   ┌──────────────────────────────┐
   │ Username: operator           │
   │ Password: operator123        │
   └──────────────────────────────┘

   Hak akses Operator:
   • Lihat Monitoring (dashboard real-time)
   • Lihat Laporan & Ekspor PDF/CSV
   • TIDAK BISA: Simulasi sensor, Hapus riwayat, Edit data master


FITUR UTAMA APLIKASI
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

📊 BERANDA (Dashboard)
   • Tampilan real-time kapasitas tempat sampah
   • Grafik monitoring dengan status indikator
   • Simulasi sensor (hanya untuk Admin)

📈 MONITORING
   • Riwayat pembacaan sensor dengan tabel detail
   • Filter per lokasi dan range tanggal
   • Visualisasi tren kapasitas

📦 DATA TEMPAT SAMPAH
   • Manajemen master data tempat sampah (hanya Admin)
   • Tambah, Edit, Hapus lokasi
   • Set status aktif/non-aktif

📋 LAPORAN
   • Laporan komprehensif dengan periode custom
   • Export ke PDF (cetak profesional dengan logo)
   • Export ke CSV/Excel dengan statistik lengkap
   • Filter per lokasi dan status

🔐 LOGOUT
   • Keluar dari aplikasi dan kembali ke login screen


TROUBLESHOOTING
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

⚠ ERROR: "Cannot open database 'SmartTrashBinDB'"
   SOLUSI:
   • Verifikasi file SmartTrashBin_DB.sql sudah dijalankan
   • Pastikan database "SmartTrashBinDB" ada di SSMS
   • Cek App.config, sesuaikan Server name sesuai SQL Server Anda

⚠ ERROR: "Login failed for user 'NT AUTHORITY\SYSTEM'"
   SOLUSI:
   • Gunakan Windows Authentication (Integrated Security=True)
   • Pastikan user Windows Anda punya akses ke SQL Server

⚠ ERROR: ".NET Framework not found"
   SOLUSI:
   • Download & install .NET Framework 4.7.2 dari microsoft.com
   • Restart komputer setelah instalasi

⚠ ERROR: "Connection timeout"
   SOLUSI:
   • Verifikasi SQL Server sudah running (Services > SQL Server)
   • Ping server: ping localhost
   • Restart SQL Server service


SUPPORT & FEEDBACK
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

Aplikasi ini adalah sistem monitoring tempat sampah berbasis sensor real-time.
Untuk pertanyaan, laporan bug, atau feature request:

📧 Email: support@smarttrashbin.local
📱 Support: +62-xxx-xxxx-xxxx


VERSION INFO
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

Aplikasi: SmartTrashBinApp v1.0
Rilis: Desember 2024
Build: Release
Target Framework: .NET 4.7.2
Database Engine: SQL Server 2016+
UI Framework: Windows Forms
Theme: Green Professional (Tema Hijau)


╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║  Terima kasih telah menggunakan SmartTrashBinApp!                           ║
║  Semoga aplikasi ini membantu meningkatkan efisiensi manajemen sampah.      ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝
