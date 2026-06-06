using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    [Index(nameof(KodeBarang), IsUnique = true)]
    public class Produk
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kode barang wajib diisi.")]
        [StringLength(50)]
        [Display(Name = "Kode Barang")]
        public string KodeBarang { get; set; }

        [Required(ErrorMessage = "Nama produk wajib diisi.")]
        [StringLength(100)]
        [Display(Name = "Nama Produk")]
        public string NamaProduk { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Required(ErrorMessage = "Harga wajib diisi.")]
        [Display(Name = "Harga")]
        public decimal Harga { get; set; }

        [Required(ErrorMessage = "Stok wajib diisi.")]
        [Display(Name = "Stok")]
        public int Stok { get; set; }

        [Required(ErrorMessage = "Kategori wajib dipilih.")]
        [Display(Name = "Kategori")]
        public int KategoriId { get; set; }

        [ForeignKey("KategoriId")]
        public Kategori? Kategori { get; set; }

        [Display(Name = "URL Gambar")]
        public string? GambarUrl { get; set; }

        [Display(Name = "Deskripsi")]
        public string? Deskripsi { get; set; }

        [Display(Name = "Diskon (%)")]
        public decimal Diskon { get; set; } = 0;

        [Display(Name = "Diskon Member (%)")]
        public decimal DiskonMember { get; set; } = 0;

        [Display(Name = "Harga Setelah Diskon")]
        public decimal HargaSetelahDiskon => Harga - (Harga * Diskon / 100);

        [Display(Name = "Harga Member")]
        public decimal HargaMember => HargaSetelahDiskon - (HargaSetelahDiskon * DiskonMember / 100);

        public ICollection<ResepBahanBaku>? ResepBahanBakus { get; set; }
    }
}
