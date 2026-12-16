using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopFlow.Inventory.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "inventory");

            migrationBuilder.CreateTable(
                name: "StockItems",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OnHand = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    Reservations = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockItems", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockItems_Sku",
                schema: "inventory",
                table: "StockItems",
                column: "Sku",
                unique: true);

            // Demo stock (same as DemoStock.Items for the in-memory mode). IP16-PRO-1TB is the flash-sale item: only 2.
            migrationBuilder.Sql("""
                INSERT INTO inventory."StockItems" ("Id", "Sku", "OnHand", "Reservations") VALUES
                    (gen_random_uuid(), 'IP16-128', 50, '[]'),
                    (gen_random_uuid(), 'IP16-PRO-1TB', 2, '[]'),
                    (gen_random_uuid(), 'APP-PRO2', 500, '[]'),
                    (gen_random_uuid(), 'CASE-01', 900, '[]');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockItems",
                schema: "inventory");
        }
    }
}
