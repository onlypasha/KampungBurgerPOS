using Microsoft.AspNetCore.Mvc;
using kampungburgerpage.Data;
using kampungburgerpage.Models;

namespace kampungburgerpage.Controllers
{
    public class TamuController : Controller
    {
        private readonly ApplicationDbContext _context;
       public TamuController(ApplicationDbContext context)
        {
            _context = context;
        }
        
        public IActionResult PilihMeja()
        {
            var mejaTersedia = _context.Mejas
                .Where(m => m.isTerisi == false).ToList()
                .OrderBy(m => m.NomorMeja)
                .ToList();

            // Jika user login sebagai Member, auto-fill nama
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Member"))
            {
                ViewBag.NamaMember = User.Identity.Name;
            }

            return View(mejaTersedia);
        }
    
        [HttpPost]
        public IActionResult Masuk(int mejaId, string namaTamu)
        {
            var meja = _context.Mejas.Find(mejaId);
            if (meja == null || meja.isTerisi)
            {
                // Meja tidak ditemukan atau sudah terisi
               return RedirectToAction("PilihMeja");
            }
            // Tandai meja sebagai terisi
            meja.isTerisi = true;
            _context.SaveChanges();
            // Simpan informasi meja di session atau cookie jika diperlukan
            HttpContext.Session.SetInt32("MejaId", meja.Id);
            HttpContext.Session.SetString("NamaTamu", namaTamu ?? "Tamu");
            
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Member"))
            {
                HttpContext.Session.SetString("Role", "Member");
            }
            else
            {
                HttpContext.Session.SetString("Role", "NonMember");
            }

            // Redirect ke halaman pemesanan atau halaman utama
            // Artinya: Pindah ke MenuController, jalankan Action Index
            return RedirectToAction("Index", "Menu");
        }

        [HttpPost]
        public IActionResult Keluar()
        {
            // Ambil MejaId dari session
            var mejaId = HttpContext.Session.GetInt32("MejaId");
            
            if (mejaId.HasValue)
            {
                // Kosongkan meja (set isTerisi = false)
                var meja = _context.Mejas.Find(mejaId.Value);
                if (meja != null)
                {
                    meja.isTerisi = false;
                    _context.SaveChanges();
                }
            }
            
            // Hapus semua data session
            HttpContext.Session.Clear();
            
            // Redirect ke halaman utama
            return RedirectToAction("Index", "Home");
        }
    }
}
