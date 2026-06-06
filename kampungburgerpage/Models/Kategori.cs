using System.ComponentModel.DataAnnotations;

namespace kampungburgerpage.Models
{
    public class Kategori
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string NamaKategori { get; set; }

        public ICollection<Produk>? Produks { get; set; }
    }
}
