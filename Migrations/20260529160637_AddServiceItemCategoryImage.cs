using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilliardClub.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceItemCategoryImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "ServiceItems",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "ServiceItems");
        }
    }
}
