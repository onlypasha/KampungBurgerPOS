using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using kampungburgerpage.Models;
using kampungburgerpage.Data;
using kampungburgerpage.Helpers;

namespace kampungburgerpage.Controllers
{
    public class MenuController : Controller
    {
        public readonly ApplicationDbContext _context;

        public MenuController(ApplicationDbContext context)
        {
            _context = context;
        }

        //GET: /Menu
        public IActionResult Index()
        {
            var nomorMeja = HttpContext.Session.GetString("NomorMeja");
            var namaTamu = HttpContext.Session.GetString("NamaTamu");
                
            ViewBag.InfoTamu =  nomorMeja != null
                ? $"Meja #{nomorMeja} - {namaTamu}"
                : "Take away / Belum pilih meja";

            // Cek apakah user login sebagai Member
            ViewBag.IsMember = User.Identity?.IsAuthenticated == true && User.IsInRole("Member");

            var listProduk = _context.Produks
                .Include(p => p.Kategori)
                .ToList();

            ViewBag.Categories = _context.Kategoris.OrderBy(k => k.NamaKategori).ToList();

            return View(listProduk);
        }

    }
}
