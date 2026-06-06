using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusPembayaranToTransaksi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MidtransOrderId",
                table: "Transaksis",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StatusPembayaran",
                table: "Transaksis",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MidtransOrderId",
                table: "Transaksis");

            migrationBuilder.DropColumn(
                name: "StatusPembayaran",
                table: "Transaksis");
        }
    }
}
