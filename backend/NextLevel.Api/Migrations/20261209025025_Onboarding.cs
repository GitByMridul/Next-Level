using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NextLevel.Api.Migrations
{
    /// <inheritdoc />
    public partial class Onboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MainGoal",
                table: "Players",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OnboardedAtUtc",
                table: "Players",
                type: "TEXT",
                nullable: true);

            // Players who existed before the questionnaire already set up their quests: don't send them through it.
            migrationBuilder.Sql("UPDATE \"Players\" SET \"OnboardedAtUtc\" = \"CreatedAtUtc\";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MainGoal",
                table: "Players");

            migrationBuilder.DropColumn(
                name: "OnboardedAtUtc",
                table: "Players");
        }
    }
}
