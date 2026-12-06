using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSectorsItemsAndPurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShoppingListItems_Items_ItemId",
                table: "ShoppingListItems");

            migrationBuilder.DropIndex(
                name: "IX_ShoppingListItems_ItemId",
                table: "ShoppingListItems");

            migrationBuilder.DropColumn(
                name: "ItemId",
                table: "ShoppingListItems");

            // Items no longer store a quantity; every piece is an ItemUnit row now.
            // (Quantity is dropped further down, after old quantities are turned into units.)
            migrationBuilder.AddColumn<int>(
                name: "SectorId",
                table: "Items",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ShoppingListItems",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "ShoppingListItems",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRemoved",
                table: "ShoppingListItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SectorId",
                table: "ShoppingListItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PurchaseId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedOn",
                table: "Labs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                table: "Items",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Purchases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BoughtOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsReverted = table.Column<bool>(type: "bit", nullable: false),
                    RevertedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabId = table.Column<int>(type: "int", nullable: false),
                    BoughtById = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RevertedById = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Purchases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Purchases_AspNetUsers_BoughtById",
                        column: x => x.BoughtById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Purchases_AspNetUsers_RevertedById",
                        column: x => x.RevertedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Purchases_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sectors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sectors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sectors_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedItem = table.Column<bool>(type: "bit", nullable: false),
                    PurchaseId = table.Column<int>(type: "int", nullable: false),
                    ShoppingListItemId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseLines_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PurchaseLines_Purchases_PurchaseId",
                        column: x => x.PurchaseId,
                        principalTable: "Purchases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PurchaseLines_ShoppingListItems_ShoppingListItemId",
                        column: x => x.ShoppingListItemId,
                        principalTable: "ShoppingListItems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ItemUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Condition = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConditionChangedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    PurchaseLineId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemUnits_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ItemUnits_PurchaseLines_PurchaseLineId",
                        column: x => x.PurchaseLineId,
                        principalTable: "PurchaseLines",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShoppingListItems_SectorId",
                table: "ShoppingListItems",
                column: "SectorId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_PurchaseId",
                table: "Notifications",
                column: "PurchaseId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_SectorId_Name",
                table: "Items",
                columns: new[] { "SectorId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_ItemUnits_ItemId",
                table: "ItemUnits",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemUnits_PurchaseLineId",
                table: "ItemUnits",
                column: "PurchaseLineId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLines_ItemId",
                table: "PurchaseLines",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLines_PurchaseId",
                table: "PurchaseLines",
                column: "PurchaseId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseLines_ShoppingListItemId",
                table: "PurchaseLines",
                column: "ShoppingListItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_BoughtById",
                table: "Purchases",
                column: "BoughtById");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_LabId",
                table: "Purchases",
                column: "LabId");

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_RevertedById",
                table: "Purchases",
                column: "RevertedById");

            migrationBuilder.CreateIndex(
                name: "IX_Sectors_LabId",
                table: "Sectors",
                column: "LabId");

            // Existing data (if any): put old items / to-buy entries into a "General" sector
            // of their lab and turn each old item quantity into that many "New" units.
            migrationBuilder.Sql(@"
INSERT INTO Sectors (Name, Description, CreatedOn, IsDeleted, LabId)
SELECT N'General', NULL, SYSUTCDATETIME(), 0, l.Id
FROM Labs l
WHERE EXISTS (SELECT 1 FROM Items i WHERE i.LabId = l.Id)
   OR EXISTS (SELECT 1 FROM ShoppingListItems s WHERE s.LabId = l.Id);

UPDATE i SET SectorId = s.Id
FROM Items i JOIN Sectors s ON s.LabId = i.LabId AND s.Name = N'General';

UPDATE e SET SectorId = s.Id
FROM ShoppingListItems e JOIN Sectors s ON s.LabId = e.LabId AND s.Name = N'General';

WITH Numbers AS (
    SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS N
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO ItemUnits (Condition, CreatedOn, ConditionChangedOn, ItemId, PurchaseLineId)
SELECT 0, i.CreatedOn, NULL, i.Id, NULL
FROM Items i JOIN Numbers n ON n.N <= i.Quantity;
");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Items");

            migrationBuilder.AddForeignKey(
                name: "FK_Items_Sectors_SectorId",
                table: "Items",
                column: "SectorId",
                principalTable: "Sectors",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Purchases_PurchaseId",
                table: "Notifications",
                column: "PurchaseId",
                principalTable: "Purchases",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShoppingListItems_Sectors_SectorId",
                table: "ShoppingListItems",
                column: "SectorId",
                principalTable: "Sectors",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_Sectors_SectorId",
                table: "Items");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Purchases_PurchaseId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_ShoppingListItems_Sectors_SectorId",
                table: "ShoppingListItems");

            migrationBuilder.DropTable(
                name: "ItemUnits");

            migrationBuilder.DropTable(
                name: "Sectors");

            migrationBuilder.DropTable(
                name: "PurchaseLines");

            migrationBuilder.DropTable(
                name: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_ShoppingListItems_SectorId",
                table: "ShoppingListItems");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_PurchaseId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Items_SectorId_Name",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ShoppingListItems");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "ShoppingListItems");

            migrationBuilder.DropColumn(
                name: "IsRemoved",
                table: "ShoppingListItems");

            migrationBuilder.DropColumn(
                name: "SectorId",
                table: "ShoppingListItems");

            migrationBuilder.DropColumn(
                name: "PurchaseId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "DeletedOn",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "SectorId",
                table: "Items");

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "Items",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ItemId",
                table: "ShoppingListItems",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShoppingListItems_ItemId",
                table: "ShoppingListItems",
                column: "ItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShoppingListItems_Items_ItemId",
                table: "ShoppingListItems",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id");
        }
    }
}
