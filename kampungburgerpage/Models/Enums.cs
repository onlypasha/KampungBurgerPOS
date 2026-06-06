namespace kampungburgerpage.Models
{
    public enum UserRole
    {
        Supervisor,
        Owner,
        Kasir,
        HeadChef
    }

    public enum MetodePembayaran
    {
        Tunai,
        Debit,
        QRIS,
        Transfer
    }

    public enum StatusPembayaran
    {
        Pending,
        Lunas,
        Gagal,
        Expired
    }
}
