using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace kampungburgerpage.Controllers
{
    [Authorize(Roles = "Supervisor")]
    public class SupervisorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public SupervisorController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }
        
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            
            ViewBag.PenjualanHariIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi.Date == today)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            ViewBag.PenjualanBulanIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi >= startOfMonth)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            ViewBag.TransaksiHariIni = _context.Transaksis
                .Count(t => t.TanggalTransaksi.Date == today);

            ViewBag.TransaksiBulanIni = _context.Transaksis
                .Count(t => t.TanggalTransaksi >= startOfMonth);

            // Top 5 Produk Terlaris Bulan Ini
            var topProduk = await _context.DetailTransaksis
                .Include(d => d.Produk)
                .Where(d => d.Transaksi != null && d.Transaksi.TanggalTransaksi >= startOfMonth)
                .GroupBy(d => d.Produk!.NamaProduk)
                .Select(g => new { Nama = g.Key, Total = g.Sum(d => d.JumlahBarang) })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToListAsync();

            ViewBag.TopProduk = topProduk;

            // Semua Bahan Baku (urutkan menipis dulu)
            var semuaBahan = await _context.BahanBakus
                .OrderBy(b => b.StokSaatIni <= b.StokMinimum ? 0 : 1)
                .ThenBy(b => b.StokSaatIni)
                .ThenBy(b => b.NamaBahan)
                .ToListAsync();

            ViewBag.SemuaBahan = semuaBahan;
            ViewBag.JumlahBahanMenipis = semuaBahan.Count(b => b.StokSaatIni <= b.StokMinimum);

            return View();
        }

        // ─────────────────────────────────────────────
        //  LAPORAN PENJUALAN
        // ─────────────────────────────────────────────
        public async Task<IActionResult> LaporanPenjualan(DateTime? dari, DateTime? sampai)
        {
            var query = _context.Transaksis
                .Include(t => t.TransaksiDetails)!
                    .ThenInclude(d => d.Produk)
                .Include(t => t.User)
                .AsQueryable();

            // Default: bulan ini
            var defaultDari = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var effectiveDari = dari ?? defaultDari;
            var effectiveSampai = sampai ?? DateTime.Today;

            query = query.Where(t => t.TanggalTransaksi.Date >= effectiveDari.Date
                                  && t.TanggalTransaksi.Date <= effectiveSampai.Date);

            var list = await query.OrderByDescending(t => t.TanggalTransaksi).ToListAsync();

            ViewBag.Dari = effectiveDari.ToString("yyyy-MM-dd");
            ViewBag.Sampai = effectiveSampai.ToString("yyyy-MM-dd");
            ViewBag.TotalPenjualan = list.Sum(t => t.TotalBayar);
            ViewBag.JumlahTransaksi = list.Count;

            return View(list);
        }

        // ─────────────────────────────────────────────
        //  KELOLA KATEGORI
        // ─────────────────────────────────────────────
        public async Task<IActionResult> Kategori()
        {
            var list = await _context.Kategoris
                .Include(k => k.Produks)
                .OrderBy(k => k.NamaKategori)
                .ToListAsync();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TambahKategori(string namaKategori)
        {
            if (!string.IsNullOrWhiteSpace(namaKategori))
            {
                // Cek duplikat
                var exists = await _context.Kategoris.AnyAsync(k => k.NamaKategori == namaKategori);
                if (exists)
                {
                    TempData["ErrorMessage"] = $"Kategori \"{namaKategori}\" sudah ada.";
                    return RedirectToAction(nameof(Kategori));
                }

                var kategori = new Kategori { NamaKategori = namaKategori };
                _context.Kategoris.Add(kategori);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Kategori \"{namaKategori}\" berhasil ditambahkan!";
            }
            return RedirectToAction(nameof(Kategori));
        }

        [HttpGet]
        public async Task<IActionResult> EditKategori(int? id)
        {
            if (id == null) return NotFound();
            var kategori = await _context.Kategoris.FindAsync(id);
            if (kategori == null) return NotFound();
            return View(kategori);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditKategori(int id, Kategori kategori)
        {
            if (id != kategori.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(kategori);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Kategori berhasil diperbarui!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Kategoris.Any(k => k.Id == kategori.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Kategori));
            }
            return View(kategori);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HapusKategori(int id)
        {
            var kategori = await _context.Kategoris
                .Include(k => k.Produks)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (kategori == null) return NotFound();

            if (kategori.Produks != null && kategori.Produks.Any())
            {
                TempData["ErrorMessage"] = $"Kategori \"{kategori.NamaKategori}\" tidak bisa dihapus karena masih memiliki {kategori.Produks.Count} produk.";
                return RedirectToAction(nameof(Kategori));
            }

            _context.Kategoris.Remove(kategori);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Kategori \"{kategori.NamaKategori}\" berhasil dihapus!";
            return RedirectToAction(nameof(Kategori));
        }

        // ─────────────────────────────────────────────
        //  MANAJEMEN BAHAN BAKU
        // ─────────────────────────────────────────────
        public async Task<IActionResult> BahanBaku()
        {
            var list = await _context.BahanBakus
                .OrderBy(b => b.Kategori)
                .ThenBy(b => b.NamaBahan)
                .ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult TambahBahanBaku() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TambahBahanBaku(BahanBaku bahan)
        {
            if (ModelState.IsValid)
            {
                _context.BahanBakus.Add(bahan);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Bahan baku \"{bahan.NamaBahan}\" berhasil ditambahkan!";
                return RedirectToAction(nameof(BahanBaku));
            }
            return View(bahan);
        }

        [HttpGet]
        public async Task<IActionResult> EditBahanBaku(int? id)
        {
            if (id == null) return NotFound();
            var bahan = await _context.BahanBakus.FindAsync(id);
            if (bahan == null) return NotFound();
            return View(bahan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditBahanBaku(int id, BahanBaku bahan)
        {
            if (id != bahan.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.BahanBakus.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
                    if (existing == null) return NotFound();
                    bahan.StokSaatIni = existing.StokSaatIni; // Stok hanya berubah lewat Restock

                    _context.Update(bahan);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Data \"{bahan.NamaBahan}\" berhasil diperbarui!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.BahanBakus.Any(b => b.Id == bahan.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(BahanBaku));
            }
            return View(bahan);
        }

        // ─────────────────────────────────────────────
        //  RESTOCK
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Restok(int id)
        {
            var bahan = await _context.BahanBakus.FindAsync(id);
            if (bahan == null) return NotFound();
            ViewBag.BahanBaku = bahan;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restok(int id, int jumlahTambah, string? catatan)
        {
            var bahan = await _context.BahanBakus.FindAsync(id);
            if (bahan == null) return NotFound();

            if (jumlahTambah <= 0)
            {
                ModelState.AddModelError("", "Jumlah restock harus lebih dari 0.");
                ViewBag.BahanBaku = bahan;
                return View();
            }

            var userIdStr = User.FindFirstValue("UserId");
            int userId = int.TryParse(userIdStr, out int parsedId) ? parsedId : 0;

            var log = new RestokLog
            {
                BahanBakuId = id,
                JumlahTambah = jumlahTambah,
                TanggalRestok = DateTime.Now,
                CatatanOwner = catatan,
                UserId = userId
            };
            _context.RestokLogs.Add(log);

            bahan.StokSaatIni += jumlahTambah;
            _context.Update(bahan);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Restock \"{bahan.NamaBahan}\" sebanyak {jumlahTambah} {bahan.Satuan} berhasil dicatat!";
            return RedirectToAction(nameof(BahanBaku));
        }

        // ─────────────────────────────────────────────
        //  RIWAYAT RESTOCK
        // ─────────────────────────────────────────────
        public async Task<IActionResult> RiwayatRestok(DateTime? dari, DateTime? sampai)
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
