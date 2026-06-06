using System.ComponentModel.DataAnnotations;

namespace kampungburgerpage.Models
{
    public enum StatusCustomer
    {
        Member,
        NonMember
    }

    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nama wajib diisi.")]
        [Display(Name = "Nama")]
        public string Nama { get; set; }

        [Required(ErrorMessage = "Nomor telepon wajib diisi.")]
        [Display(Name = "Nomor Telepon")]
        public string NomorTelepon { get; set; }

        [Display(Name = "Kata Sandi")]
        public string? PasswordHash { get; set; }

        [Display(Name = "Status")]
        public StatusCustomer Status { get; set; }

        [Display(Name = "Total Poin")]
        public int TotalPoin { get; set; } = 0;

        public ICollection<Transaksi>? Transaksis { get; set; }
    }
}