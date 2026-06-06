using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using kampungburgerpage.Data;
using kampungburgerpage.Models;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;

namespace kampungburgerpage.Controllers
{
    public class MidtransController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public MidtransController(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Notification()
        {
            using var reader = new StreamReader(Request.Body);
            var body = await reader.ReadToEndAsync();
            using var jsonDoc = JsonDocument.Parse(body);
            var data = jsonDoc.RootElement;

            string orderId = data.GetProperty("order_id").GetString() ?? "";
            string statusCode = data.GetProperty("status_code").GetString() ?? "";
            string grossAmount = data.GetProperty("gross_amount").GetString() ?? "";
            string transactionStatus = data.GetProperty("transaction_status").GetString() ?? "";
            string signatureKey = data.GetProperty("signature_key").GetString() ?? "";

            // Verifikasi Signature
            var serverKey = _config["Midtrans:ServerKey"];
            var rawSignature = orderId + statusCode + grossAmount + serverKey;
            var hashedSignature = GetSHA512(rawSignature);

            if (signatureKey != hashedSignature)
            {
                return BadRequest("Invalid Signature");
            }

            // Jika pembayaran berhasil
            if (transactionStatus == "settlement" || transactionStatus == "capture")
            {
                var transaksi = await _context.Transaksis
                    .Include(t => t.TransaksiDetails)
                    .FirstOrDefaultAsync(t => t.MidtransOrderId == orderId);

                if (transaksi != null && transaksi.StatusPembayaran != StatusPembayaran.Lunas)
                {
                    transaksi.StatusPembayaran = StatusPembayaran.Lunas;
                    transaksi.UangDiterima = transaksi.TotalBayar; // Set uang diterima = total bayar karena QRIS

                    // Update Poin Member
                    if (transaksi.CustomerId != null)
                    {
                        var customer = await _context.Customers.FindAsync(transaksi.CustomerId);
                        if (customer != null)
                        {
                            customer.TotalPoin += (int)(transaksi.TotalBayar / 1000);
                            _context.Update(customer);
                        }
                    }

                    // Hapus item keranjang (menggunakan SessionId)
                    var items = await _context.Keranjangs
                        .Where(k => k.SessionId == transaksi.SessionId)
                        .ToListAsync();
                    if (items.Any())
                    {
                        _context.Keranjangs.RemoveRange(items);
                    }

                    await _context.SaveChangesAsync();
                }
            }
            else if (transactionStatus == "expire" || transactionStatus == "cancel" || transactionStatus == "deny")
            {
                var transaksi = await _context.Transaksis
                    .FirstOrDefaultAsync(t => t.MidtransOrderId == orderId);
                
                if (transaksi != null && transaksi.StatusPembayaran == StatusPembayaran.Pending)
                {
                    transaksi.StatusPembayaran = transactionStatus == "expire" ? StatusPembayaran.Expired : StatusPembayaran.Gagal;
                    await _context.SaveChangesAsync();
                }
            }

            return Ok();
        }

        private string GetSHA512(string input)
        {
            using var sha512 = SHA512.Create();
            var bytes = sha512.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder();
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}