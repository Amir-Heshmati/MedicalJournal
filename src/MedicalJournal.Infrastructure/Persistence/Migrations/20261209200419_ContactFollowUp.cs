using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalJournal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContactFollowUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RepliedAt",
                table: "ContactMessages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReplyText",
                table: "ContactMessages",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TrackingToken",
                table: "ContactMessages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "ContactMessages",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_ContactMessages_TrackingToken",
                table: "ContactMessages",
                column: "TrackingToken",
                unique: true,
                filter: "[TrackingToken] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ContactMessages_TrackingToken",
                table: "ContactMessages");

            migrationBuilder.DropColumn(
                name: "RepliedAt",
                table: "ContactMessages");

            migrationBuilder.DropColumn(
                name: "ReplyText",
                table: "ContactMessages");

            migrationBuilder.DropColumn(
                name: "TrackingToken",
                table: "ContactMessages");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "ContactMessages");
        }
    }
}
