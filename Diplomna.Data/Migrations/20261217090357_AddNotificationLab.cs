using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diplomna.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationLab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LabId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LabId",
                table: "Notifications",
                column: "LabId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Labs_LabId",
                table: "Notifications",
                column: "LabId",
                principalTable: "Labs",
                principalColumn: "Id");

            // Existing notifications: take the lab from what they link to.
            migrationBuilder.Sql(@"
UPDATE n SET n.LabId = i.LabId
FROM Notifications n JOIN LabInvitations i ON i.Id = n.LabInvitationId
WHERE n.LabId IS NULL;

UPDATE n SET n.LabId = p.LabId
FROM Notifications n JOIN Purchases p ON p.Id = n.PurchaseId
WHERE n.LabId IS NULL;

UPDATE n SET n.LabId = s.LabId
FROM Notifications n
JOIN AutoBuyRequests r ON r.Id = n.AutoBuyRequestId
JOIN AutoBuySettings s ON s.Id = r.AutoBuySettingId
WHERE n.LabId IS NULL;");

            // Autobuy outcomes (approved / rejected / withdrawn / removed) were sent as General (0) before
            // AutoBuyUpdate (5) existed. Their text names the lab as ""in {lab} / {sector}"".
            migrationBuilder.Sql(@"
UPDATE Notifications SET Type = 5
WHERE Type = 0 AND Message LIKE '%autobuy%';

UPDATE n SET n.LabId = lm.LabId
FROM Notifications n
JOIN LabMembers lm ON lm.UserId = n.UserId
JOIN Labs l ON l.Id = lm.LabId
WHERE n.Type = 5 AND n.LabId IS NULL
  AND CHARINDEX(' in ' + l.Name + ' / ', n.Message) > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Labs_LabId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_LabId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "LabId",
                table: "Notifications");
        }
    }
}
