using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    public class ResepBahanBaku
    {
        public int Id { get; set; }

        public int ProdukId { get; set; }
        [ForeignKey("ProdukId")]
        public Produk? Produk { get; set; }

        public int BahanBakuId { get; set; }
        [ForeignKey("BahanBakuId")]
        public BahanBaku? BahanBaku { get; set; }

        [Required]
        [Display(Name = "Jumlah Digunakan")]
        public int JumlahDigunakan { get; set; }
    }
}
