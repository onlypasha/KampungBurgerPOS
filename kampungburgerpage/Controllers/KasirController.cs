using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;

namespace kampungburgerpage.Controllers
{
    [Authorize(Roles = "Kasir,Supervisor,Owner")]
    public class KasirController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;

        public KasirController(ApplicationDbContext context, IConfiguration config, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _config = config;
            _httpClient = httpClientFactory.CreateClient();
        }

        // Dashboard Kasir
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var transaksiHariIni = await _context.Transaksis
                .Where(t => t.TanggalTransaksi.Date == today && t.StatusPembayaran == StatusPembayaran.Lunas)
                .ToListAsync();

            ViewBag.JumlahTransaksi = transaksiHariIni.Count;
            ViewBag.TotalPenjualan = transaksiHariIni.Sum(t => t.TotalBayar);

            return View();
        }

        // Form Scan QR
        public IActionResult ScanQR()
        {
            return View();
        }

        // Proses QR (cari keranjang berdasarkan kode)
        [HttpPost]
        public async Task<IActionResult> ProsesQR(string kode)
        {
            if (string.IsNullOrEmpty(kode) || kode.Length < 8)
            {
                TempData["Error"] = "Kode QR tidak valid!";
                return RedirectToAction(nameof(ScanQR));
            }

            // Cari keranjang yang SessionId-nya dimulai dengan kode ini
            var items = await _context.Keranjangs
                .Include(k => k.Produk)
                .Where(k => k.SessionId.StartsWith(kode.ToUpper()) || k.SessionId.Substring(0, 8).ToUpper() == kode.ToUpper())
                .ToListAsync();

            if (!items.Any())
            {
                TempData["Error"] = "Pesanan tidak ditemukan!";
                return RedirectToAction(nameof(ScanQR));
            }

            var sessionId = items.First().SessionId;
            var isMember = items.Any(i => i.CustomerId != null);

            var subtotal = items.Sum(i => {
                if (isMember && i.Produk != null && i.Produk.DiskonMember > 0)
                    return i.Produk.HargaMember * i.Quantity;
                return (i.Produk?.HargaSetelahDiskon ?? 0) * i.Quantity;
            });

            var tax = subtotal * 0.1m;
            var total = subtotal + tax;

            var viewModel = new BayarViewModel
            {
                SessionId = sessionId,
                Items = items,
                Subtotal = subtotal,
                TaxAmount = tax,
                TotalBayar = total,
                IsMember = isMember
            };

            return View("Bayar", viewModel);
        }

        // Proses Pembayaran
        [HttpPost]
        public async Task<IActionResult> Bayar(BayarViewModel model)
        {
            var items = await _context.Keranjangs
                .Include(k => k.Produk)
                .Where(k => k.SessionId == model.SessionId)
                .ToListAsync();

            if (!items.Any())
            {
                TempData["Error"] = "Pesanan tidak ditemukan!";
                return RedirectToAction(nameof(ScanQR));
            }

            var stokKurang = items.Where(i => i.Produk != null && i.Produk.Stok < i.Quantity).ToList();
            if (stokKurang.Any())
            {
                var pesanError = string.Join(", ", stokKurang.Select(i => $"{i.Produk!.NamaProduk} (stok: {i.Produk.Stok}, pesan: {i.Quantity})"));
                TempData["Error"] = $"Stok tidak mencukupi: {pesanError}";
                return RedirectToAction(nameof(ScanQR));
            }

            var customerId = items.FirstOrDefault(i => i.CustomerId != null)?.CustomerId;
            var isMember = customerId != null;

            var subtotal = items.Sum(i => {
                if (isMember && i.Produk != null && i.Produk.DiskonMember > 0)
                    return i.Produk.HargaMember * i.Quantity;
                return (i.Produk?.HargaSetelahDiskon ?? 0) * i.Quantity;
            });

            var tax = subtotal * 0.1m;
            var total = subtotal + tax;

            // Validasi Nominal Pembayaran
            if (model.MetodePembayaran == MetodePembayaran.Tunai)
            {
                if (model.UangDiterima < total)
                {
                    TempData["Error"] = "Pembayaran gagal: Uang yang diterima kurang dari total bayar!";
                    return RedirectToAction(nameof(ProsesQR), new { kode = model.SessionId.Substring(0, 8) });
                }
            }
            else if (model.MetodePembayaran == MetodePembayaran.QRIS)
            {
                model.UangDiterima = total; // Paksa nominal sesuai total untuk QRIS
            }

            var userIdStr = User.FindFirstValue("UserId");
            int userId = int.TryParse(userIdStr, out int parsedId) ? parsedId : 0;

            // Create Transaksi
            var transaksi = new Transaksi
            {
                TanggalTransaksi = DateTime.Now,
                UserId = userId,
                CustomerId = customerId,
                MetodePembayaran = model.MetodePembayaran,
                TotalBayar = total,
                UangDiterima = model.UangDiterima,
                SessionId = model.SessionId,
                StatusPembayaran = model.MetodePembayaran == MetodePembayaran.Tunai ? StatusPembayaran.Lunas : StatusPembayaran.Pending,
                TransaksiDetails = new List<DetailTransaksi>()
            };

            var midtransOrderId = $"POS-{model.SessionId.Substring(0, 8)}-{DateTime.Now:yyyyMMddHHmmss}";
            if (model.MetodePembayaran == MetodePembayaran.QRIS)
            {
                transaksi.MidtransOrderId = midtransOrderId;
            }

            foreach (var item in items)
            {
                var harga = (isMember && item.Produk != null && item.Produk.DiskonMember > 0)
                    ? item.Produk.HargaMember
                    : (item.Produk?.HargaSetelahDiskon ?? 0);

                transaksi.TransaksiDetails.Add(new DetailTransaksi
                {
                    ProdukId = item.ProdukId,
                    JumlahBarang = item.Quantity,
                    HargaSatuanSaatIni = harga
                });

                if (item.Produk != null)
                {
                    item.Produk.Stok -= item.Quantity;
                }
            }

            _context.Transaksis.Add(transaksi);

            if (transaksi.StatusPembayaran == StatusPembayaran.Lunas)
            {
                if (isMember)
                {
                    var customer = await _context.Customers.FindAsync(customerId);
                    if (customer != null)
                    {
                        customer.TotalPoin += (int)(total / 1000);
                        _context.Update(customer);
                    }
                }
                _context.Keranjangs.RemoveRange(items);
            }

            await _context.SaveChangesAsync();

            if (model.MetodePembayaran == MetodePembayaran.QRIS)
            {
                // Prepare Midtrans Request
                var serverKey = _config["Midtrans:ServerKey"];
                var authHeader = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{serverKey}:"));

                var itemDetails = items.Select(i => (object)new {
                    id = i.ProdukId.ToString(),
                    price = (long)((isMember && i.Produk?.DiskonMember > 0) ? i.Produk.HargaMember : (i.Produk?.HargaSetelahDiskon ?? 0)),
                    quantity = i.Quantity,
                    name = i.Produk?.NamaProduk
                }).ToList();

                itemDetails.Add(new { id = "TAX10", price = (long)tax, quantity = 1, name = "Pajak (10%)" });

                var requestBody = new
                {
                    transaction_details = new
                    {
                        order_id = midtransOrderId,
                        gross_amount = (long)total
                    },
                    item_details = itemDetails
                };

                var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
                
                var response = await _httpClient.PostAsync("https://app.sandbox.midtrans.com/snap/v1/transactions", content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(responseString);
                    var token = doc.RootElement.GetProperty("token").GetString();
                    return RedirectToAction(nameof(MenungguPembayaranQRIS), new { transaksiId = transaksi.id, snapToken = token });
                }
                else
                {
                    TempData["Error"] = "Gagal terhubung ke Midtrans: " + responseString;
                    return RedirectToAction(nameof(ScanQR));
                }
            }

            TempData["TransaksiId"] = transaksi.id;
            TempData["Kembalian"] = transaksi.Kembalian.ToString("N0");

            return RedirectToAction(nameof(CetakStruk), new { transaksiId = transaksi.id });
        }

        public IActionResult MenungguPembayaranQRIS(int transaksiId, string snapToken)
        {
            ViewBag.TransaksiId = transaksiId;
            ViewBag.SnapToken = snapToken;
            ViewBag.ClientKey = _config["Midtrans:ClientKey"];
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CekStatusTransaksi(int transaksiId)
        {
            var transaksi = await _context.Transaksis.FindAsync(transaksiId);
            if (transaksi == null) return NotFound();
            return Json(new { status = transaksi.StatusPembayaran.ToString() });
        }

        // Cetak Struk
        public async Task<IActionResult> CetakStruk(int transaksiId, string tipe = "customer")
        {
            var transaksi = await _context.Transaksis
                .Include(t => t.TransaksiDetails)!
                    .ThenInclude(d => d.Produk)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.id == transaksiId);

            if (transaksi == null) return NotFound();

            ViewBag.Tipe = tipe;
            return View(transaksi);
        }

        // Laporan Harian
        public async Task<IActionResult> LaporanHarian()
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
    }

    public class BayarViewModel
    {
        public string SessionId { get; set; } = "";
        public List<Keranjang> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalBayar { get; set; }
        public decimal UangDiterima { get; set; }
        public MetodePembayaran MetodePembayaran { get; set; }
        public bool IsMember { get; set; }
    }
}