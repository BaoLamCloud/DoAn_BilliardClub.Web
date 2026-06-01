using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilliardClub.Web.Migrations.AddPoolTableImageUrl
{
    /// <inheritdoc />
    public partial class AddPoolTableImageUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "PoolTables",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "PoolTables");
        }
    }
}
