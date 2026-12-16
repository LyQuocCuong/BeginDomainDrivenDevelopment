using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Migrations
{
    /// <inheritdoc />
    public partial class MoveOrderingToItsOwnSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ordering");

            migrationBuilder.RenameTable(
                name: "Orders",
                newName: "Orders",
                newSchema: "ordering");

            migrationBuilder.RenameTable(
                name: "Customers",
                newName: "Customers",
                newSchema: "ordering");

            migrationBuilder.RenameTable(
                name: "Carts",
                newName: "Carts",
                newSchema: "ordering");

            migrationBuilder.RenameTable(
                name: "CartItems",
                newName: "CartItems",
                newSchema: "ordering");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Orders",
                schema: "ordering",
                newName: "Orders");

            migrationBuilder.RenameTable(
                name: "Customers",
                schema: "ordering",
                newName: "Customers");

            migrationBuilder.RenameTable(
                name: "Carts",
                schema: "ordering",
                newName: "Carts");

            migrationBuilder.RenameTable(
                name: "CartItems",
                schema: "ordering",
                newName: "CartItems");
        }
    }
}
