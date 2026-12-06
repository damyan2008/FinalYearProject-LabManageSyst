using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLabInvitationsAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabInvitations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RespondedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabId = table.Column<int>(type: "int", nullable: false),
                    InvitedUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    InvitedById = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabInvitations_AspNetUsers_InvitedById",
                        column: x => x.InvitedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LabInvitations_AspNetUsers_InvitedUserId",
                        column: x => x.InvitedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LabInvitations_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LabInvitationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Notifications_LabInvitations_LabInvitationId",
                        column: x => x.LabInvitationId,
                        principalTable: "LabInvitations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabInvitations_InvitedById",
                table: "LabInvitations",
                column: "InvitedById");

            migrationBuilder.CreateIndex(
                name: "IX_LabInvitations_InvitedUserId",
                table: "LabInvitations",
                column: "InvitedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LabInvitations_LabId_InvitedUserId_Status",
                table: "LabInvitations",
                columns: new[] { "LabId", "InvitedUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LabInvitationId",
                table: "Notifications",
                column: "LabInvitationId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_CreatedOn",
                table: "Notifications",
                columns: new[] { "UserId", "CreatedOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "LabInvitations");
        }
    }
}
