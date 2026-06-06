using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kampungburgerpage.Models
{
    public class Keranjang
    {
        public int Id { get; set; }

        public string SessionId { get; set; } // Identifikasi customer guest/non-member

        public int? CustomerId { get; set; }
        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }
        
        public int ProdukId { get; set; }
        
        [ForeignKey("ProdukId")]
        public Produk? Produk { get; set; }

        public int Quantity { get; set; }

        public DateTime TanggalCreate { get; set; } = DateTime.Now;
    }
}
