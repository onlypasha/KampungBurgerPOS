# DOKUMEN DOKUMENTASI SISTEM INFORMASI KAMPUNG BURGER

---

## DAFTAR ISI
1. [BAB I: PENDAHULUAN](#bab-i-pendahuluan)
2. [BAB II: ANALISIS SISTEM (USE CASE)](#bab-ii-analisis-sistem-use-case)
3. [BAB III: IMPLEMENTASI FITUR & SCREENSHOT](#bab-iii-implementasi-fitur--screenshot)
4. [BAB IV: ALUR KERJA SISTEM (WORKFLOW)](#bab-iv-alur-kerja-sistem-workflow)

---

## BAB I: PENDAHULUAN
Sistem Informasi Kampung Burger adalah platform manajemen restoran terintegrasi yang menangani operasional dari hulu ke hilir. Fokus utama sistem ini adalah efisiensi pemesanan pelanggan melalui QR Code, manajemen stok bahan baku otomatis, dan pelaporan keuangan real-time.

---

## BAB II: ANALISIS SISTEM (USE CASE)

### 2.1 Aktor Sistem
1. **Admin:** Pengelola level tertinggi (manajemen user & sistem).
2. **Supervisor:** Pengelola stok, kategori, dan pemantauan harian.
3. **Kasir:** Pelaksana transaksi pembayaran di kasir.
4. **Tamu/Member:** Pelanggan yang melakukan pemesanan.
5. **Head Chef:** Pengelola menu dan resep.

### 2.2 Deskripsi Use Case
| No | Use Case | Aktor | Deskripsi |
|----|----------|-------|-----------|
| 1 | Pilih Meja | Tamu/Member | Memulai sesi makan dengan memilih meja yang tersedia. |
| 2 | Pesan Menu | Tamu/Member | Memilih produk, memasukkan ke keranjang, dan checkout. |
| 3 | Bayar via QRIS | Tamu/Member | Melakukan pembayaran mandiri menggunakan Midtrans. |
| 4 | Proses Pembayaran | Kasir | Scan QR pesanan pelanggan dan menerima uang tunai. |
| 5 | Cetak Struk | Kasir | Mencetak bukti pembayaran setelah transaksi lunas. |
| 6 | Kelola Bahan Baku | Supervisor | Mengupdate stok bahan dan menerima barang (restok). |
| 7 | Kelola User | Admin | Menambah, mengedit, atau menghapus akun staff. |
| 8 | Lihat Dashboard | Semua Staff | Memantau statistik penjualan sesuai hak akses. |

---

## BAB III: IMPLEMENTASI FITUR & SCREENSHOT

### 3.1 Halaman Utama & Pemesanan (Pelanggan)
Halaman ini digunakan oleh pelanggan untuk memulai pengalaman makan mereka.
> **[TEMPATKAN SCREENSHOT: Tampilan Tamu/PilihMeja.cshtml]**
> *Keterangan: Menampilkan grid meja yang tersedia (hijau) dan terisi (merah).*

> **[TEMPATKAN SCREENSHOT: Tampilan Menu/Index.cshtml]**
> *Keterangan: Daftar menu burger dengan gambar, deskripsi, dan tombol tambah ke keranjang.*

### 3.2 Dashboard Admin & Supervisor
Panel kontrol untuk melihat ringkasan performa restoran.
> **[TEMPATKAN SCREENSHOT: Tampilan Admin/Index.cshtml atau Supervisor/Index.cshtml]**
> *Keterangan: Grafik penjualan harian, jumlah transaksi, dan list bahan baku yang hampir habis.*

### 3.3 Manajemen Bahan Baku
Fitur untuk menjaga ketersediaan inventaris.
> **[TEMPATKAN SCREENSHOT: Tampilan Supervisor/BahanBaku.cshtml]**
> *Keterangan: Tabel daftar bahan baku beserta indikator stok minimum.*

### 3.4 Antarmuka Kasir (Point of Sale)
Alat bantu kasir untuk memproses pembayaran dengan cepat.
> **[TEMPATKAN SCREENSHOT: Tampilan Kasir/Bayar.cshtml]**
> *Keterangan: Rincian pesanan pelanggan, perhitungan pajak, diskon member, dan opsi metode pembayaran.*

---

## BAB IV: ALUR KERJA SISTEM (WORKFLOW)

### 4.1 Alur Pemesanan Hingga Pembayaran (End-to-End)
1. **Scan & Masuk:** Pelanggan memindai QR di meja, masuk ke sistem, dan memasukkan nama.
2. **Pemilihan Menu:** Pelanggan menjelajahi menu. Jika mereka login sebagai Member, sistem otomatis menerapkan harga member.
3. **Checkout:** Keranjang divalidasi. Jika stok bahan baku di resep tidak mencukupi, sistem memberikan peringatan.
4. **Opsi Pembayaran:**
   - **QRIS:** Pelanggan membayar langsung di meja via Midtrans. Status berubah otomatis menjadi 'Lunas' via webhook.
   - **Kasir:** Pelanggan menunjukkan ID Sesi (QR) ke kasir. Kasir memproses pembayaran tunai.
5. **Update Stok:** Setiap transaksi lunas otomatis memotong stok bahan baku berdasarkan resep produk.

### 4.2 Alur Manajemen Stok (Supervisor)
1. Sistem memberikan notifikasi di Dashboard jika ada bahan di bawah stok minimum.
2. Supervisor melakukan pemesanan ke supplier.
3. Barang datang, Supervisor menginput data di halaman **Restok**.
4. Log restok tercatat untuk audit owner.

---
*Dokumen ini dibuat secara otomatis untuk membantu penyusunan laporan proyek.*
