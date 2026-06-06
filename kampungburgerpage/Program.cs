using kampungburgerpage.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- 1. CONFIGURATION SERVICES (Wadah Alat) ---

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient();

// Session (Untuk Keranjang Belanja & Tamu)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Authentication (Untuk Login Admin/Member)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Home/Index"; // Lempar ke sini kalau belum login
        options.AccessDeniedPath = "/Home/Index";
        options.Cookie.Name = "KampungBurgerAuth";
        options.ExpireTimeSpan = TimeSpan.FromHours(1); // Login bertahan 1 jam
    });

builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- 2. MIDDLEWARE PIPELINE (Urutan Jalan Raya) ---

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// [PENTING] Aktifkan ini agar Bootstrap/CSS terbaca!
app.UseStaticFiles();

app.UseRouting();

// [PENTING] Urutan Kemanan: Session -> Auth -> Authorization
app.UseSession();        // 1. Ambil tas belanja (Session)
app.UseAuthentication(); // 2. Cek KTP (Login siapa?)
app.UseAuthorization();  // 3. Cek izin (Boleh masuk ruang Admin?)

app.MapStaticAssets(); // Fitur .NET 9 (Biarkan saja)

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();