using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class AddDiskonMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiskonMember",
                table: "Produks",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiskonMember",
                table: "Produks");
        }
    }
}
