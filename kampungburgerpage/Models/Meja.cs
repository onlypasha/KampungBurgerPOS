using System.ComponentModel.DataAnnotations;

namespace kampungburgerpage.Models
{
    public class Meja
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string NomorMeja { get; set; }

        public bool isTerisi { get; set; } = false;
    }
}
