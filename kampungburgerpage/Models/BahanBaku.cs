using System.ComponentModel.DataAnnotations;

namespace kampungburgerpage.Models
{
    public class BahanBaku
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nama bahan wajib diisi.")]
        [StringLength(100)]
        [Display(Name = "Nama Bahan")]
        public string NamaBahan { get; set; }

        [Required(ErrorMessage = "Satuan wajib diisi.")]
        [StringLength(20)]
        [Display(Name = "Satuan")]
        public string Satuan { get; set; }

        [Required(ErrorMessage = "Stok saat ini wajib diisi.")]
        [Display(Name = "Stok Saat Ini")]
        public int StokSaatIni { get; set; } = 0;

        [Required(ErrorMessage = "Stok minimum wajib diisi.")]
        [Display(Name = "Stok Minimum")]
        public int StokMinimum { get; set; } = 5;

        [StringLength(50)]
        [Display(Name = "Kategori")]
        public string? Kategori { get; set; }

        public bool StokMenipis => StokSaatIni <= StokMinimum;

        public ICollection<RestokLog>? RestokLogs { get; set; }
        public ICollection<ResepBahanBaku>? ResepBahanBakus { get; set; }
    }
}
