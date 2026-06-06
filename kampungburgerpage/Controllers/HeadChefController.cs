using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace kampungburgerpage.Controllers
{
    [Authorize(Roles = "HeadChef")]
    public class HeadChefController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public HeadChefController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var totalMenu = await _context.Produks.CountAsync();
            var totalKategori = await _context.Kategoris.CountAsync();
            
            ViewBag.TotalMenu = totalMenu;
            ViewBag.TotalKategori = totalKategori;

            // List 5 menu terbaru
            var menuTerbaru = await _context.Produks
                .Include(p => p.Kategori)
                .OrderByDescending(p => p.Id)
                .Take(5)
                .ToListAsync();

            return View(menuTerbaru);
        }

        // ─────────────────────────────────────────────
        //  KELOLA PRODUK / MENU
        // ─────────────────────────────────────────────
        public IActionResult Produk()
        {
            var listProduk = _context.Produks
                .Include(p => p.Kategori)
                .Include(p => p.ResepBahanBakus!)
                    .ThenInclude(r => r.BahanBaku)
                .OrderByDescending(p => p.Id)
                .ToList();
            ViewBag.KategoriId = _context.Kategoris.ToList();
            ViewBag.BahanBakuList = _context.BahanBakus.OrderBy(b => b.NamaBahan).ToList();
            return View(listProduk);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TambahProduk(Produk produk, IFormFile? fileGambar, int[]? bahanBakuIds, int[]? jumlahDigunakan)
        {
            ModelState.Remove("GambarUrl");
            ModelState.Remove("Kategori");
            ModelState.Remove("ResepBahanBakus");
            if (ModelState.IsValid)
            {
                if (fileGambar != null)
                {
                    string folderUpload = Path.Combine(_webHostEnvironment.WebRootPath, "images", "menu");
                    if (!Directory.Exists(folderUpload)) Directory.CreateDirectory(folderUpload);

                    string namaFileUnik = Guid.NewGuid().ToString() + "_" + fileGambar.FileName;
                    string filePath = Path.Combine(folderUpload, namaFileUnik);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await fileGambar.CopyToAsync(fileStream);
                    }

                    produk.GambarUrl = "/images/menu/" + namaFileUnik;
                }

                _context.Add(produk);
                await _context.SaveChangesAsync();

                // Simpan resep bahan baku
                if (bahanBakuIds != null && jumlahDigunakan != null)
                {
                    for (int i = 0; i < bahanBakuIds.Length; i++)
                    {
                        if (i < jumlahDigunakan.Length && jumlahDigunakan[i] > 0)
                        {
                            var resep = new ResepBahanBaku
                            {
                                ProdukId = produk.Id,
                                BahanBakuId = bahanBakuIds[i],
                                JumlahDigunakan = jumlahDigunakan[i]
                            };
                            _context.ResepBahanBakus.Add(resep);
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Menu berhasil ditambahkan!";
                return RedirectToAction(nameof(Produk));
            }

            return RedirectToAction(nameof(Produk));
        }

        public async Task<IActionResult> EditProduk(int? id)
        {
            if (id == null) return NotFound();

            var produk = await _context.Produks.FindAsync(id);
            if (produk == null) return NotFound();

            ViewBag.KategoriId = _context.Kategoris.ToList();
            return View(produk);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduk(int id, Produk produk, IFormFile? fileGambar)
        {
            if (id != produk.Id) return NotFound();

            ModelState.Remove("Kategori");
            ModelState.Remove("GambarUrl");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingProduk = await _context.Produks.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
                    if (existingProduk == null) return NotFound();

                    if (fileGambar != null)
                    {
                        string folderUpload = Path.Combine(_webHostEnvironment.WebRootPath, "images", "menu");
                        if (!Directory.Exists(folderUpload)) Directory.CreateDirectory(folderUpload);

                        string namaFileUnik = Guid.NewGuid().ToString() + "_" + fileGambar.FileName;
                        string filePath = Path.Combine(folderUpload, namaFileUnik);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await fileGambar.CopyToAsync(fileStream);
                        }

                        if (!string.IsNullOrEmpty(existingProduk.GambarUrl))
                        {
                            var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, existingProduk.GambarUrl.TrimStart('/'));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        produk.GambarUrl = "/images/menu/" + namaFileUnik;
                    }
                    else
                    {
                        produk.GambarUrl = existingProduk.GambarUrl;
                    }

                    _context.Update(produk);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Produks.Any(e => e.Id == produk.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Produk));
            }
            ViewBag.KategoriId = _context.Kategoris.ToList();
            return View(produk);
        }

        [HttpGet]
        public IActionResult GetNextKodeBarang(int kategoriId)
        {
            var kategori = _context.Kategoris.Find(kategoriId);
            if (kategori == null) return Json(new { kode = "" });

            string prefix = new string(kategori.NamaKategori.Where(char.IsLetter).Take(3).ToArray()).ToUpper();
            
            var lastProduk = _context.Produks
                .Where(p => p.KodeBarang.StartsWith(prefix))
                .OrderByDescending(p => p.KodeBarang)
                .FirstOrDefault();

            int nextNumber = 1;
            if (lastProduk != null)
            {
                string numberPart = lastProduk.KodeBarang.Substring(prefix.Length);
                if (int.TryParse(numberPart, out int number))
                {
                    nextNumber = number + 1;
                }
            }

            string nextKode = $"{prefix}{nextNumber:D3}";
            return Json(new { kode = nextKode });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HapusProduk(int id)
        {
            var produk = await _context.Produks.FindAsync(id);
            if (produk != null)
            {
                if (!string.IsNullOrEmpty(produk.GambarUrl))
                {
                    var pathGambar = Path.Combine(_webHostEnvironment.WebRootPath, produk.GambarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(pathGambar)) System.IO.File.Delete(pathGambar);
                }

                _context.Produks.Remove(produk);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Produk));
        }
    }
}
