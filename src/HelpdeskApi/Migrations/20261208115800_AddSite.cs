using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpdeskApi.Migrations
{
    /// <inheritdoc />
    public partial class AddSite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Site",
                table: "Tickets",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Site",
                table: "Tickets");
        }
    }
}
