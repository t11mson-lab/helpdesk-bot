using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpdeskApi.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WorkType",
                table: "Tickets",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "WorkTypeId",
                table: "Tickets",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WorkType",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "WorkTypeId",
                table: "Tickets");
        }
    }
}
