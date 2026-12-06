using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalJournal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PublicationPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoAlt",
                table: "Publications",
                type: "nvarchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "PhotoBytes",
                table: "Publications",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoContentType",
                table: "Publications",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoAlt",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "PhotoBytes",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "PhotoContentType",
                table: "Publications");
        }
    }
}
