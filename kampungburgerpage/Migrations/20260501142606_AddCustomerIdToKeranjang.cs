using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerIdToKeranjang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Keranjangs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Keranjangs_CustomerId",
                table: "Keranjangs",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Keranjangs_Customers_CustomerId",
                table: "Keranjangs",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Keranjangs_Customers_CustomerId",
                table: "Keranjangs");

            migrationBuilder.DropIndex(
                name: "IX_Keranjangs_CustomerId",
                table: "Keranjangs");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Keranjangs");
        }
    }
}
