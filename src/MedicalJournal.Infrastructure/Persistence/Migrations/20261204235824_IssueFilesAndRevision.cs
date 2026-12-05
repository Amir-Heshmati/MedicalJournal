using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalJournal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IssueFilesAndRevision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReviewNote",
                table: "Publications",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Cover",
                table: "Issues",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Pdf",
                table: "Issues",
                type: "varbinary(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewNote",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "Cover",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "Pdf",
                table: "Issues");
        }
    }
}
