using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextLevel.Api.Migrations
{
    /// <inheritdoc />
    public partial class Contracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ContractDays",
                table: "Players",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ContractStartDate",
                table: "Players",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PowerStartDate",
                table: "Players",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContractDays",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "ContractStartDate",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "PowerStartDate",
                table: "Players");
        }
    }
}
