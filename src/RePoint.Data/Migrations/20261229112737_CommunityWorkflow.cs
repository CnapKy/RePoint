using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RePoint.Data.Migrations
{
    /// <inheritdoc />
    public partial class CommunityWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications");

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledUtc",
                table: "HandoverRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "HandoverRequests",
                type: "nvarchar(350)",
                maxLength: 350,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmissionId",
                table: "HandoverRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedUtc",
                table: "CollectionPoints",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDirectoryOnly",
                table: "CollectionPoints",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OperatorId",
                table: "CollectionPoints",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceKey",
                table: "CollectionPoints",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ActivityEntry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OccurredUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityEntry", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Favorite",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PointId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Favorite", x => new { x.UserId, x.PointId });
                    table.ForeignKey(
                        name: "FK_Favorite_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Favorite_CollectionPoints_PointId",
                        column: x => x.PointId,
                        principalTable: "CollectionPoints",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Participation",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Participation", x => new { x.UserId, x.CampaignId });
                    table.ForeignKey(
                        name: "FK_Participation_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Participation_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "CollectionPoints",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CheckedUtc", "IsDirectoryOnly", "OperatorId", "SourceKey" },
                values: new object[] { null, false, null, null });

            migrationBuilder.UpdateData(
                table: "CollectionPoints",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CheckedUtc", "IsDirectoryOnly", "OperatorId", "SourceKey" },
                values: new object[] { null, false, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_CreatedAtUtc",
                table: "Notifications",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HandoverRequests_UserId_SubmissionId",
                table: "HandoverRequests",
                columns: new[] { "UserId", "SubmissionId" },
                unique: true,
                filter: "[SubmissionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionPoints_OperatorId",
                table: "CollectionPoints",
                column: "OperatorId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionPoints_SourceKey",
                table: "CollectionPoints",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Point_Location",
                table: "CollectionPoints",
                sql: "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180)");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityEntry_OccurredUtc",
                table: "ActivityEntry",
                column: "OccurredUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Favorite_PointId",
                table: "Favorite",
                column: "PointId");

            migrationBuilder.CreateIndex(
                name: "IX_Participation_CampaignId",
                table: "Participation",
                column: "CampaignId");

            migrationBuilder.AddForeignKey(
                name: "FK_CollectionPoints_AspNetUsers_OperatorId",
                table: "CollectionPoints",
                column: "OperatorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CollectionPoints_AspNetUsers_OperatorId",
                table: "CollectionPoints");

            migrationBuilder.DropTable(
                name: "ActivityEntry");

            migrationBuilder.DropTable(
                name: "Favorite");

            migrationBuilder.DropTable(
                name: "Participation");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_CreatedAtUtc",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_HandoverRequests_UserId_SubmissionId",
                table: "HandoverRequests");

            migrationBuilder.DropIndex(
                name: "IX_CollectionPoints_OperatorId",
                table: "CollectionPoints");

            migrationBuilder.DropIndex(
                name: "IX_CollectionPoints_SourceKey",
                table: "CollectionPoints");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Point_Location",
                table: "CollectionPoints");

            migrationBuilder.DropColumn(
                name: "CancelledUtc",
                table: "HandoverRequests");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "HandoverRequests");

            migrationBuilder.DropColumn(
                name: "SubmissionId",
                table: "HandoverRequests");

            migrationBuilder.DropColumn(
                name: "CheckedUtc",
                table: "CollectionPoints");

            migrationBuilder.DropColumn(
                name: "IsDirectoryOnly",
                table: "CollectionPoints");

            migrationBuilder.DropColumn(
                name: "OperatorId",
                table: "CollectionPoints");

            migrationBuilder.DropColumn(
                name: "SourceKey",
                table: "CollectionPoints");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");
        }
    }
}
