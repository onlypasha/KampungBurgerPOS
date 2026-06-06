using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kampungburgerpage.Migrations
{
    /// <inheritdoc />
    public partial class AddBahanBakuAndRestokLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BahanBakus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NamaBahan = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Satuan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StokSaatIni = table.Column<int>(type: "int", nullable: false),
                    StokMinimum = table.Column<int>(type: "int", nullable: false),
                    Kategori = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BahanBakus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestokLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BahanBakuId = table.Column<int>(type: "int", nullable: false),
                    JumlahTambah = table.Column<int>(type: "int", nullable: false),
                    TanggalRestok = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CatatanOwner = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestokLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RestokLogs_BahanBakus_BahanBakuId",
                        column: x => x.BahanBakuId,
                        principalTable: "BahanBakus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RestokLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RestokLogs_BahanBakuId",
                table: "RestokLogs",
                column: "BahanBakuId");

            migrationBuilder.CreateIndex(
                name: "IX_RestokLogs_UserId",
                table: "RestokLogs",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RestokLogs");

            migrationBuilder.DropTable(
                name: "BahanBakus");
        }
    }
}
