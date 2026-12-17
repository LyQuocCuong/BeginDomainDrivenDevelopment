using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopFlow.Inventory.Infrastructure.Migrations
{
    /// <summary>
    /// Lab 31: Reservation gained HoldUntil. Reservations live in ONE jsonb column, so there is no column to add: old
    /// rows simply have no "HoldUntil" key, read as null (= held until shipped, as before). The migration only keeps
    /// EF Core's model snapshot in step (otherwise Migrate() reports pending model changes).
    /// </summary>
    public partial class ReservationHoldUntil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing to change in the database (see the summary).
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
