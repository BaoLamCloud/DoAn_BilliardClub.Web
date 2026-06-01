using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilliardClub.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPoolTableDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "PoolTables",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Note",
                table: "PoolTables");
        }
    }
}
