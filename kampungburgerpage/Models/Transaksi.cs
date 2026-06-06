using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    public class Transaksi
    {
        public int id { get; set; }
        public DateTime TanggalTransaksi { get; set; } = DateTime.Now;
        public int? CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }

        public int? UserId { get; set; }
        [ForeignKey("UserId")]
        public User? User { get; set; } 

        public MetodePembayaran MetodePembayaran { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalBayar { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UangDiterima { get; set; }

        public decimal Kembalian => UangDiterima - TotalBayar;

        public ICollection<DetailTransaksi>? TransaksiDetails { get; set; }

        public int? MejaId { get; set; }

        [ForeignKey("MejaId")]
        public Meja? Meja { get; set; }

        public string? SessionId { get; set; }

        public StatusPembayaran StatusPembayaran { get; set; } = StatusPembayaran.Lunas;
        
        public string? MidtransOrderId { get; set; }
    }
}
