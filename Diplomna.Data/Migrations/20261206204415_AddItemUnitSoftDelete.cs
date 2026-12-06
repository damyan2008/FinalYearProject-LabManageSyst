using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddItemUnitSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedOn",
                table: "ItemUnits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "ItemUnits",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedOn",
                table: "ItemUnits");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ItemUnits");
        }
    }
}
