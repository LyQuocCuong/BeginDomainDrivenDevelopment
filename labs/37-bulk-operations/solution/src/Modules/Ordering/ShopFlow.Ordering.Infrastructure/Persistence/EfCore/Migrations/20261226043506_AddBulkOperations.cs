using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Migrations
{
    /// <inheritdoc />
    public partial class AddBulkOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ArchivedAt",
                schema: "ordering",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MarketplaceReference",
                schema: "ordering",
                table: "Orders",
                type: "character varying(61)",
                maxLength: 61,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MarketplaceImports",
                schema: "ordering",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Marketplace = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Account = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceImports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketplaceImportRows",
                schema: "ordering",
                columns: table => new
                {
                    ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                    RowNo = table.Column<int>(type: "integer", nullable: false),
                    OrderNo = table.Column<string>(type: "text", nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Problem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketplaceImportRows", x => new { x.ImportId, x.RowNo });
                    table.ForeignKey(
                        name: "FK_MarketplaceImportRows_MarketplaceImports_ImportId",
                        column: x => x.ImportId,
                        principalSchema: "ordering",
                        principalTable: "MarketplaceImports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_MarketplaceReference",
                schema: "ordering",
                table: "Orders",
                column: "MarketplaceReference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarketplaceImportRows",
                schema: "ordering");

            migrationBuilder.DropTable(
                name: "MarketplaceImports",
                schema: "ordering");

            migrationBuilder.DropIndex(
                name: "IX_Orders_MarketplaceReference",
                schema: "ordering",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                schema: "ordering",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "MarketplaceReference",
                schema: "ordering",
                table: "Orders");
        }
    }
}
