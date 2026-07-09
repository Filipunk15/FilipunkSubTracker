using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SubTrackerPro.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIban : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Iban",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Iban",
                table: "AspNetUsers");
        }
    }
}
