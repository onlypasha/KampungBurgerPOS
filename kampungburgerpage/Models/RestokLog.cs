using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    public class RestokLog
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Bahan Baku")]
        public int BahanBakuId { get; set; }

        [ForeignKey("BahanBakuId")]
        public BahanBaku? BahanBaku { get; set; }

        [Required]
        [Display(Name = "Jumlah Ditambah")]
        public int JumlahTambah { get; set; }

        [Display(Name = "Tanggal Restock")]
        public DateTime TanggalRestok { get; set; } = DateTime.Now;

        [StringLength(200)]
        [Display(Name = "Catatan")]
        public string? CatatanOwner { get; set; }

        // ID User (Owner) yang melakukan restock
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}
