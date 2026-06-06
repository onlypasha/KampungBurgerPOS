using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class AddResepBahanBaku : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ResepBahanBakus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProdukId = table.Column<int>(type: "int", nullable: false),
                    BahanBakuId = table.Column<int>(type: "int", nullable: false),
                    JumlahDigunakan = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResepBahanBakus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResepBahanBakus_BahanBakus_BahanBakuId",
                        column: x => x.BahanBakuId,
                        principalTable: "BahanBakus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ResepBahanBakus_Produks_ProdukId",
                        column: x => x.ProdukId,
                        principalTable: "Produks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ResepBahanBakus_BahanBakuId",
                table: "ResepBahanBakus",
                column: "BahanBakuId");

            migrationBuilder.CreateIndex(
                name: "IX_ResepBahanBakus_ProdukId",
                table: "ResepBahanBakus",
                column: "ProdukId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ResepBahanBakus");
        }
    }
}
