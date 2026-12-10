using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Admission.DAL.Migrations
{
    /// <inheritdoc />
    public partial class RankingSourceSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdmissionRankingSnapshot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    StageId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionRankingSnapshot", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdmissionRankingSnapshot_AdmissionStages_StageId_CampaignId",
                        columns: x => new { x.StageId, x.CampaignId },
                        principalTable: "AdmissionStages",
                        principalColumns: new[] { "Id", "CampaignId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionRankingSnapshot_RequestId",
                table: "AdmissionRankingSnapshot",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionRankingSnapshot_StageId_CampaignId",
                table: "AdmissionRankingSnapshot",
                columns: new[] { "StageId", "CampaignId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdmissionRankingSnapshot");
        }
    }
}
