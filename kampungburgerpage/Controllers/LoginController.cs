using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using kampungburgerpage.Data;
using kampungburgerpage.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace kampungburgerpage.Controllers
{
    public class LoginController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoginController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Login
        // Ini menggantikan fungsi OnGet()
        public IActionResult Index()
        {
            // Jika user sudah login, tendang ke Dashboard
            if (User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home"); // Atau ke Dashboard
            }

            // PENTING: Karena nama file view Anda "_LoginGate.cshtml" (bukan Index.cshtml),
            // kita harus sebutkan namanya secara eksplisit.
            return View("_LoginGate");
        }

        // POST: /Login/Masuk
        // Ini menggantikan fungsi OnPostAsync()
        [HttpPost]
        public async Task<IActionResult> Masuk(string username, string password, string? returnUrl = null)
        {
            // --- SKENARIO 1: LOGIN SEBAGAI ADMIN (Hardcoded) ---
            // Admin tidak ada di database, langsung cek string di sini.
            if (username == "admin_pasha" && password == "adamain123")
            {
                // Buat Tiket Spesial Admin
                var claimsAdmin = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "Super Admin"),
            new Claim(ClaimTypes.Role, "Admin") // Role "Dewa"
        };

                var claimsIdentityAdmin = new ClaimsIdentity(claimsAdmin, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentityAdmin));

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction("Index", "Admin");
            }

            // --- SKENARIO 2: LOGIN SEBAGAI CUSTOMER (Member) ---
            // Cek database untuk pelanggan
            string inputHash = HashPassword(password);

            var user = _context.Users
                .FirstOrDefault(u => u.Username == username && u.PasswordHash == inputHash);

            if (user != null)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim(ClaimTypes.Role, user.Role.ToString()) 
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                switch (user.Role)
                {
                    case UserRole.Owner:
                        return RedirectToAction("Index", "Owner");
                    case UserRole.Kasir:
                        return RedirectToAction("Index", "Kasir");
                    case UserRole.Supervisor:
                        return RedirectToAction("Index", "Supervisor");
                    case UserRole.HeadChef:
                        return RedirectToAction("Index", "HeadChef");
                    default:
                        return RedirectToAction("Index", "Home");
                }

            }

            var member = _context.Customers
                .FirstOrDefault(u => u.Nama == username && u.PasswordHash == inputHash && u.Status == StatusCustomer.Member);

            if (member != null)
            {

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, member.Nama),
                    new Claim("UserId", member.Id.ToString()), // Simpan ID Customer
                    new Claim(ClaimTypes.Role, "Member") // Role Member
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction("Member", "Dashboard"); // Arahkan ke dashboard member
            }

            // Jika Admin salah dan Customer tidak ketemu   
            TempData["LoginError"] = "Username atau Password salah, atau Anda bukan member.";
            TempData["OpenLoginModal"] = true;
            return RedirectToAction("Index", "Home");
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

        // POST: /Login/Register
        // Action untuk mendaftarkan member baru
        [HttpPost]
        public async Task<IActionResult> Register(string nama, string telepon, string password)
        {
            // Validasi: Cek apakah username sudah ada
            var existingUsername = _context.Customers
                .FirstOrDefault(c => c.Nama == nama && c.Status == StatusCustomer.Member);

            if (existingUsername != null)
            {
                TempData["RegisterError"] = "Username sudah digunakan. Silakan pilih username lain.";
                TempData["OpenRegisterModal"] = true;
                return RedirectToAction("Index", "Home");
            }

            // Validasi: Cek apakah nomor telepon sudah terdaftar
            var existingPhone = _context.Customers
                .FirstOrDefault(c => c.NomorTelepon == telepon && c.Status == StatusCustomer.Member);

            if (existingPhone != null)
            {
                TempData["RegisterError"] = "Nomor HP sudah terdaftar. Silakan gunakan nomor lain.";
                TempData["OpenRegisterModal"] = true;
                return RedirectToAction("Index", "Home");
            }

            // Validasi: Password minimal 4 karakter
            if (string.IsNullOrEmpty(password) || password.Length < 4)
            {
                TempData["RegisterError"] = "Password minimal 4 karakter.";
                TempData["OpenRegisterModal"] = true;
                return RedirectToAction("Index", "Home");
            }

            // Buat customer baru
            var newMember = new Customer
            {
                Nama = nama,
                NomorTelepon = telepon,
                PasswordHash = HashPassword(password),
                Status = StatusCustomer.Member
            };

            _context.Customers.Add(newMember);
            await _context.SaveChangesAsync();

            // Set feedback sukses
            TempData["RegisterSuccess"] = $"Selamat {nama}! Akun member Anda berhasil dibuat. Silakan login.";
            TempData["OpenLoginModal"] = true;

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Keluar()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}