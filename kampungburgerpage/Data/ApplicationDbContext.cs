using Microsoft.EntityFrameworkCore;
using kampungburgerpage.Models;
using Microsoft.Identity.Client;

namespace kampungburgerpage.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Produk> Produks { get; set; }
        public DbSet<Kategori> Kategoris { get; set; }
        public DbSet<Transaksi> Transaksis { get; set; }
        public DbSet<DetailTransaksi> DetailTransaksis { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Meja> Mejas { get; set; }
        public DbSet<Keranjang> Keranjangs { get; set; }
        public DbSet<BahanBaku> BahanBakus { get; set; }
        public DbSet<RestokLog> RestokLogs { get; set; }
        public DbSet<ResepBahanBaku> ResepBahanBakus { get; set; }

    }
}
