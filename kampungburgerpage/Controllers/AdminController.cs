using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using kampungburgerpage.Data;
using kampungburgerpage.Models;
using System.Security.Cryptography;
using System.Text;

namespace kampungburgerpage.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);

            // Statistik Penjualan (Hanya yang Lunas)
            var penjualanHariIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            var penjualanBulanIni = _context.Transaksis
                .Where(t => t.TanggalTransaksi >= startOfMonth && t.StatusPembayaran == StatusPembayaran.Lunas)
                .Sum(t => (decimal?)t.TotalBayar) ?? 0;

            var transaksiHariIni = _context.Transaksis
                .Count(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas);

            // Monitoring Bahan Baku Menipis
            var bahanStokMenipis = _context.BahanBakus
                .Where(b => b.StokSaatIni <= b.StokMinimum)
                .OrderBy(b => b.StokSaatIni)
                .Take(5)
                .ToList();

            ViewBag.PenjualanHariIni = penjualanHariIni;
            ViewBag.PenjualanBulanIni = penjualanBulanIni;
            ViewBag.TransaksiHariIni = transaksiHariIni;
            ViewBag.BahanStokMenipis = bahanStokMenipis;

            return View();
        }

        // --- USER MANAGEMENT ---

        public IActionResult Users()
        {
            var users = _context.Users.OrderBy(u => u.Id).ToList();
            return View(users);
        }

        public IActionResult TambahUser()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TambahUser(User user, string Password)
        {
            ModelState.Remove("PasswordHash"); // Kita isi manual
            if (ModelState.IsValid)
            {
                user.PasswordHash = HashPassword(Password);
                _context.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Users));
            }
            return View(user);
        }

        public async Task<IActionResult> EditUser(int? id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, User user, string? Password)
        {
            if (id != user.Id) return NotFound();
            ModelState.Remove("PasswordHash");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
                    if (existingUser == null) return NotFound();

                    if (!string.IsNullOrEmpty(Password))
                    {
                        user.PasswordHash = HashPassword(Password);
                    }
                    else
                    {
                        user.PasswordHash = existingUser.PasswordHash;
                    }

                    _context.Update(user);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Users.Any(e => e.Id == user.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Users));
            }
            return View(user);
        }

        public async Task<IActionResult> HapusUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Users));
        }

        // --- MEJA MANAGEMENT ---

        public IActionResult Meja()
        {
            var listMeja = _context.Mejas.OrderBy(m => m.NomorMeja).ToList();
            return View(listMeja);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatusMeja(int id)
        {
            var meja = await _context.Mejas.FindAsync(id);
            if (meja != null)
            {
                meja.isTerisi = !meja.isTerisi;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Meja));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TambahMeja(string nomorMeja)
        {
            if (!string.IsNullOrEmpty(nomorMeja))
            {
                var meja = new Meja { NomorMeja = nomorMeja, isTerisi = false };
                _context.Mejas.Add(meja);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Meja));
        }

        public async Task<IActionResult> HapusMeja(int id)
        {
            var meja = await _context.Mejas.FindAsync(id);
            if (meja != null)
            {
                _context.Mejas.Remove(meja);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Meja));
        }

        // --- LAPORAN PENJUALAN ---

        public async Task<IActionResult> Laporan(DateTime? dari, DateTime? sampai)
        {
            // Default: bulan ini
            var today = DateTime.Today;
            var effectiveDari = dari ?? new DateTime(today.Year, today.Month, 1);
            var effectiveSampai = sampai ?? today;

            var query = _context.Transaksis
                .Include(t => t.User)
                .Include(t => t.TransaksiDetails)!
                    .ThenInclude(d => d.Produk)
                .Where(t => t.TanggalTransaksi.Date >= effectiveDari.Date 
                         && t.TanggalTransaksi.Date <= effectiveSampai.Date
                         && t.StatusPembayaran == StatusPembayaran.Lunas);

            var transactions = await query.OrderByDescending(t => t.TanggalTransaksi).ToListAsync();

            // Statistik Ringkasan
            ViewBag.TotalPenjualan = transactions.Sum(t => t.TotalBayar);
            ViewBag.JumlahTransaksi = transactions.Count;
            ViewBag.RataRataTransaksi = transactions.Any() ? transactions.Average(t => t.TotalBayar) : 0;

            // Top 5 Produk Terlaris dalam periode ini
            var topProduk = await _context.DetailTransaksis
                .Include(d => d.Produk)
                .Where(d => d.Transaksi != null 
                         && d.Transaksi.TanggalTransaksi.Date >= effectiveDari.Date 
                         && d.Transaksi.TanggalTransaksi.Date <= effectiveSampai.Date
                         && d.Transaksi.StatusPembayaran == StatusPembayaran.Lunas)
                .GroupBy(d => d.Produk!.NamaProduk)
                .Select(g => new { 
                    Nama = g.Key, 
                    TotalTerjual = g.Sum(d => d.JumlahBarang),
                    TotalPendapatan = g.Sum(d => d.JumlahBarang * d.HargaSatuanSaatIni)
                })
                .OrderByDescending(x => x.TotalTerjual)
                .Take(5)
                .ToListAsync();

            ViewBag.TopProduk = topProduk;
            ViewBag.Dari = effectiveDari.ToString("yyyy-MM-dd");
            ViewBag.Sampai = effectiveSampai.ToString("yyyy-MM-dd");

            return View(transactions);
        }

        private string HashPassword(string rawPassword)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawPassword));
                var builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++) builder.Append(bytes[i].ToString("x2"));
                return builder.ToString();
            }
        }
    }
}
