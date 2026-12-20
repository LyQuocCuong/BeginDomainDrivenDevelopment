using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopFlow.Loyalty.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialLoyalty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "loyalty");

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "loyalty",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Balance = table.Column<int>(type: "integer", nullable: false),
                    Tier = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    Entries = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                });

            // Initial load (written by hand): Ordering's demo customers become members — same ids, same tier. In
            // production this is a one-off copy of ordering."Customers" (tier + LoyaltyPoints) run before the switch.
            // (Raw SQL: InsertData cannot name the jsonb column of a complex collection.)
            migrationBuilder.Sql("""
                INSERT INTO loyalty."Accounts" ("Id", "Balance", "Tier", "Entries") VALUES
                  ('0193f0aa-0000-7000-8000-000000000001', 0, 'Regular', '[]'),
                  ('0193f0aa-0000-7000-8000-000000000002', 5000, 'Gold', '[]');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "loyalty");
        }
    }
}
