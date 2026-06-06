using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace kampungburgerpage.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Dashboard
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Admin");
            if (User.IsInRole("Owner"))
                return RedirectToAction("Index", "Owner");
            if (User.IsInRole("Supervisor"))
                return RedirectToAction("Index", "Supervisor");
            if (User.IsInRole("Kasir"))
                return RedirectToAction("Index", "Kasir");
            if (User.IsInRole("Member"))
                return RedirectToAction(nameof(Member));

            return RedirectToAction("Index", "Home");
        }

        // GET: /Dashboard/Member
        [Authorize(Roles = "Member")]
        public async Task<IActionResult> Member()
        {
            var memberName = User.Identity?.Name;
            ViewBag.MemberName = memberName;

            // Cari data customer member
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Nama == memberName && c.Status == StatusCustomer.Member);

            if (customer != null)
            {
                ViewBag.TotalPoin = customer.TotalPoin;
                
                // Hitung total pesanan member (Hanya yang Lunas)
                var totalPesanan = await _context.Transaksis
                    .Where(t => t.CustomerId == customer.Id && t.StatusPembayaran == StatusPembayaran.Lunas)
                    .CountAsync();
                ViewBag.TotalPesanan = totalPesanan;

                // Hitung total belanja member (Hanya yang Lunas)
                var totalBelanja = await _context.Transaksis
                    .Where(t => t.CustomerId == customer.Id && t.StatusPembayaran == StatusPembayaran.Lunas)
                    .SumAsync(t => (decimal?)t.TotalBayar) ?? 0;
                ViewBag.TotalBelanja = totalBelanja;

                // Tentukan level member berdasarkan total poin
                string levelMember;
                if (customer.TotalPoin >= 5000)
                    levelMember = "🥇 Gold";
                else if (customer.TotalPoin >= 2000)
                    levelMember = "🥈 Silver";
                else
                    levelMember = "🥉 Bronze";
                ViewBag.LevelMember = levelMember;
            }
            else
            {
                ViewBag.TotalPoin = 0;
                ViewBag.TotalPesanan = 0;
                ViewBag.TotalBelanja = 0m;
                ViewBag.LevelMember = "🥉 Bronze";
            }
            
            return View();
        }

        // GET: /Dashboard/PilihMeja (Member-specific table selection)
        [Authorize(Roles = "Member")]
        public IActionResult PilihMeja()
        {
            var mejaTersedia = _context.Mejas
                .Where(m => m.isTerisi == false)
                .OrderBy(m => m.NomorMeja)
                .ToList();

            ViewBag.NamaMember = User.Identity?.Name;
            return View(mejaTersedia);
        }

        // POST: /Dashboard/MasukMember
        [HttpPost]
        [Authorize(Roles = "Member")]
        public IActionResult MasukMember(int mejaId)
        {
            var meja = _context.Mejas.Find(mejaId);
            if (meja == null || meja.isTerisi)
            {
                TempData["WarningMessage"] = "Meja tidak tersedia. Silakan pilih meja lain.";
                return RedirectToAction(nameof(PilihMeja));
            }

            // Tandai meja sebagai terisi
            meja.isTerisi = true;
            _context.SaveChanges();

            // Simpan informasi meja & member di session
            HttpContext.Session.SetInt32("MejaId", meja.Id);
            HttpContext.Session.SetString("NamaTamu", User.Identity?.Name ?? "Member");
            HttpContext.Session.SetString("Role", "Member");

            // Langsung ke halaman menu
            return RedirectToAction("Index", "Menu");
        }

        // GET: /Dashboard/RiwayatPesanan
        [Authorize(Roles = "Member")]
        public async Task<IActionResult> RiwayatPesanan()
        {
            var memberName = User.Identity?.Name;
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Nama == memberName && c.Status == StatusCustomer.Member);

            var transaksis = new List<Transaksi>();

            if (customer != null)
            {
                transaksis = await _context.Transaksis
                    .Include(t => t.TransaksiDetails!)
                        .ThenInclude(d => d.Produk)
                    .Where(t => t.CustomerId == customer.Id && t.StatusPembayaran == StatusPembayaran.Lunas)
                    .OrderByDescending(t => t.TanggalTransaksi)
                    .ToListAsync();
            }

            return View(transaksis);
        }
    }
}
