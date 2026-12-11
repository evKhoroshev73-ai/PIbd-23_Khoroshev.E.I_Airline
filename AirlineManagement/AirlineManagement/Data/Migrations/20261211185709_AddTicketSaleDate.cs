using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineManagement.Data.Migrations
{
    public partial class AddTicketSaleDate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "SaleDate",
                table: "TicketSaleItems",
                type: "date",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SaleDate",
                table: "TicketSaleItems");
        }
    }
}
