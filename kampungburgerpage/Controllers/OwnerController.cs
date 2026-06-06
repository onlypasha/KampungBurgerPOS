using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace kampungburgerpage.Controllers
{
    [Authorize(Roles = "Owner")]
    public class OwnerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OwnerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ─────────────────────────────────────────────
        //  DASHBOARD OWNER (Read-Only)
        // ─────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);

            // Statistik Penjualan (Hanya yang Lunas)
            ViewBag.PenjualanHariIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            ViewBag.PenjualanBulanIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi >= startOfMonth && t.StatusPembayaran == StatusPembayaran.Lunas)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            ViewBag.TransaksiHariIni = _context.Transaksis
                .Count(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas);

            // Bahan Baku Menipis (informasi saja, tanpa tombol aksi)
            var bahanMenipis = await _context.BahanBakus
                .Where(b => b.StokSaatIni <= b.StokMinimum)
                .OrderBy(b => b.StokSaatIni)
                .Take(5)
                .ToListAsync();

            ViewBag.BahanMenipis = bahanMenipis;
            ViewBag.JumlahBahanMenipis = await _context.BahanBakus
                .CountAsync(b => b.StokSaatIni <= b.StokMinimum);

            return View();
        }

        // ─────────────────────────────────────────────
        //  EXPORT EXCEL ACTIONS
        // ─────────────────────────────────────────────

        public async Task<IActionResult> ExportLaporanPenjualan(DateTime? dari, DateTime? sampai)
        {
            var effectiveDari = dari ?? DateTime.Today;
            var effectiveSampai = sampai ?? DateTime.Today;

            var transactions = await _context.Transaksis
                .Include(t => t.User)
                .Where(t => t.TanggalTransaksi.Date >= effectiveDari.Date && t.TanggalTransaksi.Date <= effectiveSampai.Date && t.StatusPembayaran == StatusPembayaran.Lunas)
                .OrderByDescending(t => t.TanggalTransaksi)
                .ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Daftar Transaksi");
                var currentRow = 1;

                // Header
                worksheet.Cell(currentRow, 1).Value = "ID";
                worksheet.Cell(currentRow, 2).Value = "Waktu";
                worksheet.Cell(currentRow, 3).Value = "Kasir";
                worksheet.Cell(currentRow, 4).Value = "Metode";
                worksheet.Cell(currentRow, 5).Value = "Total Bayar";

                var headerRange = worksheet.Range(1, 1, 1, 5);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.OrangePeel;
                headerRange.Style.Font.FontColor = XLColor.White;

                // Data
                foreach (var t in transactions)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = t.id;
                    worksheet.Cell(currentRow, 2).Value = t.TanggalTransaksi.ToString("dd/MM/yyyy HH:mm");
                    worksheet.Cell(currentRow, 3).Value = t.User?.Username ?? "-";
                    worksheet.Cell(currentRow, 4).Value = t.MetodePembayaran.ToString();
                    worksheet.Cell(currentRow, 5).Value = t.TotalBayar;
                    worksheet.Cell(currentRow, 5).Style.NumberFormat.Format = "#,##0";
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Laporan_Penjualan_{effectiveDari:yyyyMMdd}_{effectiveSampai:yyyyMMdd}.xlsx");
                }
            }
        }

        public async Task<IActionResult> ExportRiwayatRestok(DateTime? dari, DateTime? sampai)
        {
            var query = _context.RestokLogs
                .Include(r => r.BahanBaku)
                .Include(r => r.User)
                .AsQueryable();

            if (dari.HasValue) query = query.Where(r => r.TanggalRestok.Date >= dari.Value.Date);
            if (sampai.HasValue) query = query.Where(r => r.TanggalRestok.Date <= sampai.Value.Date);

            var logs = await query.OrderByDescending(r => r.TanggalRestok).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Riwayat Restok");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Tanggal";
                worksheet.Cell(currentRow, 2).Value = "Bahan Baku";
                worksheet.Cell(currentRow, 3).Value = "Jumlah";
                worksheet.Cell(currentRow, 4).Value = "Satuan";
                worksheet.Cell(currentRow, 5).Value = "Supervisor";

                var headerRange = worksheet.Range(1, 1, 1, 5);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.GreenPigment;
                headerRange.Style.Font.FontColor = XLColor.White;

                foreach (var log in logs)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = log.TanggalRestok.ToString("dd/MM/yyyy HH:mm");
                    worksheet.Cell(currentRow, 2).Value = log.BahanBaku?.NamaBahan ?? "-";
                    worksheet.Cell(currentRow, 3).Value = log.JumlahTambah;
                    worksheet.Cell(currentRow, 4).Value = log.BahanBaku?.Satuan ?? "-";
                    worksheet.Cell(currentRow, 5).Value = log.User?.Username ?? "-";
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Riwayat_Restok.xlsx");
                }
            }
        }

        public async Task<IActionResult> ExportStatusStok()
        {
            var bahan = await _context.BahanBakus.OrderBy(b => b.NamaBahan).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Status Stok");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Nama Bahan";
                worksheet.Cell(currentRow, 2).Value = "Stok Saat Ini";
                worksheet.Cell(currentRow, 3).Value = "Stok Minimum";
                worksheet.Cell(currentRow, 4).Value = "Satuan";
                worksheet.Cell(currentRow, 5).Value = "Status";

                var headerRange = worksheet.Range(1, 1, 1, 5);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.DarkBlue;
                headerRange.Style.Font.FontColor = XLColor.White;

                foreach (var b in bahan)
                {
                    currentRow++;
                    var isMenipis = b.StokSaatIni <= b.StokMinimum;
                    worksheet.Cell(currentRow, 1).Value = b.NamaBahan;
                    worksheet.Cell(currentRow, 2).Value = b.StokSaatIni;
                    worksheet.Cell(currentRow, 3).Value = b.StokMinimum;
                    worksheet.Cell(currentRow, 4).Value = b.Satuan;
                    worksheet.Cell(currentRow, 5).Value = isMenipis ? "MENIPIS" : "AMAN";
                    
                    if (isMenipis)
                    {
                        worksheet.Cell(currentRow, 5).Style.Font.FontColor = XLColor.Red;
                        worksheet.Cell(currentRow, 5).Style.Font.Bold = true;
                    }
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Status_Stok_Bahan_Baku.xlsx");
                }
            }
        }

        // ─────────────────────────────────────────────
        //  READ-ONLY VIEWS
        // ─────────────────────────────────────────────
        public async Task<IActionResult> LihatKasir()
        {
            var today = DateTime.Today;
            var transaksiHariIni = await _context.Transaksis
                .Where(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas)
                .ToListAsync();

            ViewBag.JumlahTransaksi = transaksiHariIni.Count;
            ViewBag.TotalPenjualan = transaksiHariIni.Sum(t => t.TotalBayar);

            return View();
        }

        public async Task<IActionResult> LihatLaporanHarian()
        {
            var today = DateTime.Today;
            var transaksiHariIni = await _context.Transaksis
                .Include(t => t.TransaksiDetails)!
                    .ThenInclude(d => d.Produk)
                .Include(t => t.User)
                .Where(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas)
                .OrderByDescending(t => t.TanggalTransaksi)
                .ToListAsync();

            ViewBag.TotalPenjualan = transaksiHariIni.Sum(t => t.TotalBayar);
            ViewBag.JumlahTransaksi = transaksiHariIni.Count;

            return View(transaksiHariIni);
        }

        public async Task<IActionResult> LihatSupervisor()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);

            ViewBag.PenjualanBulanIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi >= startOfMonth && t.StatusPembayaran == StatusPembayaran.Lunas)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            ViewBag.TransaksiBulanIni = _context.Transaksis
                .Count(t => t.TanggalTransaksi >= startOfMonth && t.StatusPembayaran == StatusPembayaran.Lunas);

            var topProduk = await _context.DetailTransaksis
                .Include(d => d.Produk)
                .Where(d => d.Transaksi != null && d.Transaksi.TanggalTransaksi >= startOfMonth && d.Transaksi.StatusPembayaran == StatusPembayaran.Lunas)
                .GroupBy(d => d.Produk!.NamaProduk)
                .Select(g => new { Nama = g.Key, Total = g.Sum(d => d.JumlahBarang) })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToListAsync();

            ViewBag.TopProduk = topProduk;

            // Bahan baku menipis (informasi)
            var bahanMenipis = await _context.BahanBakus
                .Where(b => b.StokSaatIni <= b.StokMinimum)
                .OrderBy(b => b.StokSaatIni)
                .Take(5)
                .ToListAsync();

            ViewBag.BahanMenipis = bahanMenipis;

            return View();
        }

        // ─────────────────────────────────────────────
        //  READ-ONLY: RIWAYAT RESTOCK SUPERVISOR
        // ─────────────────────────────────────────────
        public async Task<IActionResult> LihatRiwayatRestok(DateTime? dari, DateTime? sampai)
        {
            var query = _context.RestokLogs
                .Include(r => r.BahanBaku)
                .Include(r => r.User)
                .AsQueryable();

            if (dari.HasValue)
                query = query.Where(r => r.TanggalRestok.Date >= dari.Value.Date);

            if (sampai.HasValue)
                query = query.Where(r => r.TanggalRestok.Date <= sampai.Value.Date);

            var list = await query.OrderByDescending(r => r.TanggalRestok).ToListAsync();

            ViewBag.Dari = dari?.ToString("yyyy-MM-dd");
            ViewBag.Sampai = sampai?.ToString("yyyy-MM-dd");

            return View(list);
        }
    }
}
