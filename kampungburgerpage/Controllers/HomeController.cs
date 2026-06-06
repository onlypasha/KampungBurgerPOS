using System.Diagnostics;
using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace kampungburgerpage.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [Route("tentang-kami")]
        public IActionResult About()
        {
            return View();
        }

        [Route("showcase-menu")]
        public async Task<IActionResult> ShowcaseMenu()
        {
            // Ambil semua produk dari database, grouped by Kategori
            var produks = await _context.Produks
                .Include(p => p.Kategori)
                .Where(p => p.Stok > 0) // Hanya tampilkan yang masih ada stok
                .OrderBy(p => p.Kategori != null ? p.Kategori.NamaKategori : "")
                .ThenBy(p => p.NamaProduk)
                .ToListAsync();

            // Group by kategori
            var grouped = produks
                .GroupBy(p => p.Kategori?.NamaKategori ?? "Lainnya")
                .ToDictionary(g => g.Key, g => g.ToList());

            ViewBag.MenuGrouped = grouped;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
