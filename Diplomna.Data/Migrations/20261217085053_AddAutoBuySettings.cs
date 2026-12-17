using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAutoBuySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AutoBuySettingId",
                table: "Purchases",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ShoppingListItemId",
                table: "PurchaseLines",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "AutoBuyRequestId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacedByPurchaseLineId",
                table: "ItemUnits",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AutoBuySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: true),
                    DayOfMonth = table.Column<int>(type: "int", nullable: true),
                    TimeOfDay = table.Column<TimeOnly>(type: "time", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActivatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextRunOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastRunOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabId = table.Column<int>(type: "int", nullable: false),
                    SectorId = table.Column<int>(type: "int", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoBuySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutoBuySettings_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutoBuySettings_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AutoBuySettings_Sectors_SectorId",
                        column: x => x.SectorId,
                        principalTable: "Sectors",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AutoBuyRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RespondedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AutoBuySettingId = table.Column<int>(type: "int", nullable: false),
                    RequestedById = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ReviewedById = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoBuyRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutoBuyRequests_AspNetUsers_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutoBuyRequests_AspNetUsers_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutoBuyRequests_AutoBuySettings_AutoBuySettingId",
                        column: x => x.AutoBuySettingId,
                        principalTable: "AutoBuySettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AutoBuySettingItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AutoBuySettingId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoBuySettingItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutoBuySettingItems_AutoBuySettings_AutoBuySettingId",
                        column: x => x.AutoBuySettingId,
                        principalTable: "AutoBuySettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AutoBuySettingItems_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AutoBuyExcludedUnits",
                columns: table => new
                {
                    AutoBuySettingItemId = table.Column<int>(type: "int", nullable: false),
                    ItemUnitId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoBuyExcludedUnits", x => new { x.AutoBuySettingItemId, x.ItemUnitId });
                    table.ForeignKey(
                        name: "FK_AutoBuyExcludedUnits_AutoBuySettingItems_AutoBuySettingItemId",
                        column: x => x.AutoBuySettingItemId,
                        principalTable: "AutoBuySettingItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AutoBuyExcludedUnits_ItemUnits_ItemUnitId",
                        column: x => x.ItemUnitId,
                        principalTable: "ItemUnits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_AutoBuySettingId",
                table: "Purchases",
                column: "AutoBuySettingId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_AutoBuyRequestId",
                table: "Notifications",
                column: "AutoBuyRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemUnits_ReplacedByPurchaseLineId",
                table: "ItemUnits",
                column: "ReplacedByPurchaseLineId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuyExcludedUnits_ItemUnitId",
                table: "AutoBuyExcludedUnits",
                column: "ItemUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuyRequests_AutoBuySettingId",
                table: "AutoBuyRequests",
                column: "AutoBuySettingId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuyRequests_RequestedById",
                table: "AutoBuyRequests",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuyRequests_ReviewedById",
                table: "AutoBuyRequests",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettingItems_AutoBuySettingId_ItemId",
                table: "AutoBuySettingItems",
                columns: new[] { "AutoBuySettingId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettingItems_ItemId",
                table: "AutoBuySettingItems",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettings_CreatedById",
                table: "AutoBuySettings",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettings_LabId",
                table: "AutoBuySettings",
                column: "LabId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettings_SectorId",
                table: "AutoBuySettings",
                column: "SectorId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoBuySettings_Status_NextRunOn",
                table: "AutoBuySettings",
                columns: new[] { "Status", "NextRunOn" });

            migrationBuilder.AddForeignKey(
                name: "FK_ItemUnits_PurchaseLines_ReplacedByPurchaseLineId",
                table: "ItemUnits",
                column: "ReplacedByPurchaseLineId",
                principalTable: "PurchaseLines",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_AutoBuyRequests_AutoBuyRequestId",
                table: "Notifications",
                column: "AutoBuyRequestId",
                principalTable: "AutoBuyRequests",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_AutoBuySettings_AutoBuySettingId",
                table: "Purchases",
                column: "AutoBuySettingId",
                principalTable: "AutoBuySettings",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ItemUnits_PurchaseLines_ReplacedByPurchaseLineId",
                table: "ItemUnits");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_AutoBuyRequests_AutoBuyRequestId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_AutoBuySettings_AutoBuySettingId",
                table: "Purchases");

            migrationBuilder.DropTable(
                name: "AutoBuyExcludedUnits");

            migrationBuilder.DropTable(
                name: "AutoBuyRequests");

            migrationBuilder.DropTable(
                name: "AutoBuySettingItems");

            migrationBuilder.DropTable(
                name: "AutoBuySettings");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_AutoBuySettingId",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_AutoBuyRequestId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_ItemUnits_ReplacedByPurchaseLineId",
                table: "ItemUnits");

            migrationBuilder.DropColumn(
                name: "AutoBuySettingId",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "AutoBuyRequestId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ReplacedByPurchaseLineId",
                table: "ItemUnits");

            migrationBuilder.AlterColumn<int>(
                name: "ShoppingListItemId",
                table: "PurchaseLines",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
