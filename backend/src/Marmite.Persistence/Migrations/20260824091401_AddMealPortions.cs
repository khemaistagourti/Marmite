using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marmite.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMealPortions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MealPortions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealPortions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MealPortions_meal_offers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "meal_offers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MealPortions_OfferId",
                table: "MealPortions",
                column: "OfferId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MealPortions");
        }
    }
}
