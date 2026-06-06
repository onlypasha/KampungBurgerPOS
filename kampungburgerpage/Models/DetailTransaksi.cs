using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    public class DetailTransaksi
    {
        public int Id { get; set; }
        public int TransaksiId { get; set; }

        [ForeignKey("TransaksiId")]
        public Transaksi Transaksi { get; set; }
        public int ProdukId { get; set; }

        [ForeignKey("ProdukId")]
        public Produk Produk { get; set; }
        public int JumlahBarang { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal HargaSatuanSaatIni { get; set; }
        public decimal subTotal => JumlahBarang * HargaSatuanSaatIni;
    }
}
