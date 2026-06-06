using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace kampungburgerpage.Controllers
{
    public class KeranjangController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const string SessionCookieName = "CartSessionId";

        public KeranjangController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string GetSessionId()
        {
            if (HttpContext.Request.Cookies.TryGetValue(SessionCookieName, out string? sessionId))
            {
                return sessionId ?? Guid.NewGuid().ToString();
            }
            else
            {
                sessionId = Guid.NewGuid().ToString();
                var cookieOptions = new CookieOptions
                {
                    Expires = DateTime.Now.AddDays(7),
                    HttpOnly = true,
                    IsEssential = true
                };
                HttpContext.Response.Cookies.Append(SessionCookieName, sessionId, cookieOptions);
                return sessionId;
            }
        }

        public async Task<IActionResult> Tambah(int id)
        {
            var sessionId = GetSessionId();
            
            // Re-fetch produk dari database untuk memastikan stok terbaru (Point #2)
            var produk = await _context.Produks.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (produk == null) return NotFound();

            // Cek apakah user adalah member untuk menyimpan CustomerId
            int? memberId = null;
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Member"))
            {
                var userIdStr = User.FindFirstValue("UserId");
                if (int.TryParse(userIdStr, out int parsedId)) memberId = parsedId;
            }

            var keranjangItem = await _context.Keranjangs
                .FirstOrDefaultAsync(k => k.SessionId == sessionId && k.ProdukId == id);

            int currentQty = keranjangItem?.Quantity ?? 0;
            
            // Validasi stok yang lebih ketat
            if (produk.Stok <= 0)
            {
                TempData["WarningMessage"] = $"Maaf, stok \"{produk.NamaProduk}\" sedang habis.";
                return RedirectToAction("Index", "Menu");
            }

            if (currentQty + 1 > produk.Stok)
            {
                TempData["WarningMessage"] = $"Gagal menambah. Stok tersisa hanya {produk.Stok} pcs.";
                return RedirectToAction("Index", "Menu");
            }

            if (keranjangItem != null)
            {
                keranjangItem.Quantity++;
                keranjangItem.CustomerId = memberId;
                _context.Update(keranjangItem);
            }
            else
            {
                var newItem = new Keranjang
                {
                    SessionId = sessionId,
                    ProdukId = id,
                    Quantity = 1,
                    TanggalCreate = DateTime.Now,
                    CustomerId = memberId
                };
                _context.Add(newItem);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Menu");
        }

        public async Task<IActionResult> Index()
        {
            var sessionId = GetSessionId();
            var items = await _context.Keranjangs
                .Include(k => k.Produk)
                .Where(k => k.SessionId == sessionId)
                .ToListAsync();

            // Cek apakah user adalah member
            var isMember = User.Identity?.IsAuthenticated == true && User.IsInRole("Member");
            ViewBag.IsMember = isMember;

            // Hitung subtotal berdasarkan status member
            decimal subtotal = 0;
            foreach (var item in items)
            {
                if (item.Produk != null)
                {
                    var harga = isMember && item.Produk.DiskonMember > 0 
                        ? item.Produk.HargaMember 
                        : item.Produk.HargaSetelahDiskon;
                    subtotal += harga * item.Quantity;
                }
            }

            var viewModel = new KeranjangViewModel
            {
                Items = items,
                Subtotal = subtotal,
            };

            // Tax 10%
            viewModel.TaxAmount = viewModel.Subtotal * 0.1m;
            viewModel.TotalBayar = viewModel.Subtotal + viewModel.TaxAmount;

            return View(viewModel);
        }

        public async Task<IActionResult> Hapus(int id)
        {
            var item = await _context.Keranjangs.FindAsync(id);
            if (item != null)
            {
                _context.Keranjangs.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Checkout()
        {
            var sessionId = GetSessionId();

            // Cek apakah sudah dibayar
            var isPaid = await _context.Transaksis.AnyAsync(t => t.SessionId == sessionId);
            if (isPaid) return RedirectToAction(nameof(Selesai));

            var items = await _context.Keranjangs
                .Include(k => k.Produk)
                .Where(k => k.SessionId == sessionId)
                .ToListAsync();

            if (!items.Any()) return RedirectToAction(nameof(Index));

            // Cek apakah user adalah member
            var isMember = User.Identity?.IsAuthenticated == true && User.IsInRole("Member");

            // Hitung total dengan harga member jika applicable
            decimal subtotal = 0;
            foreach (var item in items)
            {
                if (item.Produk != null)
                {
                    var harga = isMember && item.Produk.DiskonMember > 0 
                        ? item.Produk.HargaMember 
                        : item.Produk.HargaSetelahDiskon;
                    subtotal += harga * item.Quantity;
                }
            }
            
            var tax = subtotal * 0.1m;
            var total = subtotal + tax;

            // Ambil Nama Pemesan
            string namaPemesan = isMember ? (User.Identity?.Name ?? "Member") : (HttpContext.Session.GetString("NamaTamu") ?? "Tamu");

            // Generate Receipt String
            var receipt = isMember ? "STRUK PEMESANAN (MEMBER)\n" : "STRUK PEMESANAN (TAMU)\n";
            receipt += $"Nama: {namaPemesan}\n----------------\n";
            foreach (var item in items)
            {
                var harga = isMember && item.Produk?.DiskonMember > 0 
                    ? item.Produk.HargaMember 
                    : (item.Produk?.HargaSetelahDiskon ?? 0);
                receipt += $"{item.Produk?.NamaProduk} x{item.Quantity} = {(harga * item.Quantity):N0}\n";
            }
            receipt += $"----------------\nSubtotal: {subtotal:N0}\nPajak (10%): {tax:N0}\nTOTAL: {total:N0}\n----------------\nKode: {sessionId.Substring(0, 8).ToUpper()}";

            ViewBag.ReceiptData = receipt;
            ViewBag.Total = total;
            ViewBag.SessionId = sessionId; // Tambahkan SessionId ke ViewBag

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CheckPaymentStatus()
        {
            var sessionId = GetSessionId();
            var isPaid = await _context.Transaksis.AnyAsync(t => t.SessionId == sessionId);
            return Json(new { isPaid });
        }

        public async Task<IActionResult> Selesai()
        {
            var sessionId = GetSessionId();

            // Cek apakah sudah ada transaksi untuk session ini (artinya sudah dibayar di kasir)
            var transaksiExist = await _context.Transaksis.AnyAsync(t => t.SessionId == sessionId);

            if (!transaksiExist)
            {
                TempData["WarningMessage"] = "Harap selesaikan pembayaran di kasir terlebih dahulu.";
                return RedirectToAction(nameof(Checkout));
            }

            // Bersihkan keranjang jika masih ada (seharusnya sudah dihapus oleh kasir saat pembayaran)
            var items = await _context.Keranjangs.Where(k => k.SessionId == sessionId).ToListAsync();
            if (items.Any())
            {
                _context.Keranjangs.RemoveRange(items);
                await _context.SaveChangesAsync();
            }

            // Reset cookie
            HttpContext.Response.Cookies.Delete(SessionCookieName);

            TempData["SuccessMessage"] = "Terima kasih! Pesanan Anda sudah selesai.";
            return RedirectToAction("Index", "Menu");
        }
    }
}