using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class TambahTabelMeja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MejaId",
                table: "Transaksis",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Mejas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NomorMeja = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    isTerisi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mejas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transaksis_MejaId",
                table: "Transaksis",
                column: "MejaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transaksis_Mejas_MejaId",
                table: "Transaksis",
                column: "MejaId",
                principalTable: "Mejas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transaksis_Mejas_MejaId",
                table: "Transaksis");

            migrationBuilder.DropTable(
                name: "Mejas");

            migrationBuilder.DropIndex(
                name: "IX_Transaksis_MejaId",
                table: "Transaksis");

            migrationBuilder.DropColumn(
                name: "MejaId",
                table: "Transaksis");
        }
    }
}
