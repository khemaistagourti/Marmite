using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marmite.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    PickupCode = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    Line_MealId = table.Column<Guid>(type: "uuid", nullable: false),
                    Line_Quantity = table.Column<int>(type: "integer", nullable: false),
                    Line_AllocatedQuantity = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.PickupCode);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "orders");
        }
    }
}
