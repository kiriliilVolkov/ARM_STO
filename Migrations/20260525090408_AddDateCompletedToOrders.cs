using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarServiceARM.Migrations
{
    /// <inheritdoc />
    public partial class AddDateCompletedToOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateCompleted",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateCompleted",
                table: "Orders");
        }
    }
}
