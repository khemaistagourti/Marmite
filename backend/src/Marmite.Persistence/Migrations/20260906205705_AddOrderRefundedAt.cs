using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marmite.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderRefundedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RefundedAt",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RefundedAt",
                table: "orders");
        }
    }
}
