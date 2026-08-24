using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marmite.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMealOfferRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<HashSet<int>>(
                name: "ProvidedContainers",
                table: "meal_offers",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<HashSet<int>>(
                name: "ProvidedUtensils",
                table: "meal_offers",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "'{}'");
        }        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProvidedContainers",
                table: "meal_offers");

            migrationBuilder.DropColumn(
                name: "ProvidedUtensils",
                table: "meal_offers");
        }
    }
}
