using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalJournal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScheduledPublication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScheduledAt",
                table: "Publications",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScheduledAt",
                table: "Issues",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publications_ScheduledAt",
                table: "Publications",
                column: "ScheduledAt",
                filter: "[ScheduledAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Issues_ScheduledAt",
                table: "Issues",
                column: "ScheduledAt",
                filter: "[ScheduledAt] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Publications_ScheduledAt",
                table: "Publications");

            migrationBuilder.DropIndex(
                name: "IX_Issues_ScheduledAt",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "ScheduledAt",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "ScheduledAt",
                table: "Issues");
        }
    }
}
