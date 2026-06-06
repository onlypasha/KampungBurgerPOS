using kampungburgerpage.Models;

namespace kampungburgerpage.Models
{
    public class KeranjangViewModel
    {
        public List<Keranjang> Items { get; set; } = new List<Keranjang>();
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalBayar { get; set; }
    }
}
