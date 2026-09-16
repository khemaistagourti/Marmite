using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marmite.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMealOfferPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "meal_offers",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Price",
                table: "meal_offers");
        }
    }
}
