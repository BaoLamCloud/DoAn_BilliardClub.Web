using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilliardClub.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddTableTypeToPoolTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TableType",
                table: "PoolTables",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TableType",
                table: "PoolTables");
        }
    }
}
