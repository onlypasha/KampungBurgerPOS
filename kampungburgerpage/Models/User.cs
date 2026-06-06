using System.ComponentModel.DataAnnotations;

namespace kampungburgerpage.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nama pengguna wajib diisi.")]
        [StringLength(50)]
        [Display(Name = "Nama Pengguna")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Kata sandi wajib diisi.")]
        [Display(Name = "Kata Sandi")]
        public string PasswordHash { get; set; }

        [Required(ErrorMessage = "Peran pengguna wajib dipilih.")]
        [Display(Name = "Peran")]
        public UserRole Role { get; set; }
    }
}
