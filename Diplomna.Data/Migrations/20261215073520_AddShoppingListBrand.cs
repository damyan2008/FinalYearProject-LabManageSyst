using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShoppingListBrand : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "ShoppingListItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "ShoppingListItems");
        }
    }
}
