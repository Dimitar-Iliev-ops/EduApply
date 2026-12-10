using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Ranking.DAL.Migrations
{
    /// <inheritdoc />
    public partial class RankingExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RankingRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    StageId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AdministratorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FailureCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankingRuns", x => x.Id);
                    table.CheckConstraint("CK_Run_Identity", "[CampaignId]>0 AND [StageId]>0 AND [Version]>0");
                    table.CheckConstraint("CK_Run_Publication", "([Status]='Published' AND [PublishedUtc] IS NOT NULL AND [PublishedBy] IS NOT NULL AND [CompletedUtc] IS NOT NULL) OR ([Status]<>'Published' AND [PublishedUtc] IS NULL AND [PublishedBy] IS NULL)");
                    table.CheckConstraint("CK_Run_Status", "[Status] IN ('Pending','Running','Completed','Failed','Published')");
                });

            migrationBuilder.CreateTable(
                name: "ExecutionLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Event = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExecutionLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExecutionLogs_RankingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "RankingRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InputSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceVersion = table.Column<int>(type: "int", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CapturedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InputSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InputSnapshots_RankingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "RankingRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RankingCandidateSnapshots",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    IdentitySubjectId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RegistrationNumber = table.Column<long>(type: "bigint", nullable: false),
                    InputJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankingCandidateSnapshots", x => new { x.RunId, x.ApplicationId });
                    table.CheckConstraint("CK_RankingCandidate_Identity", "[ApplicationId]>0 AND [RegistrationNumber]>0");
                    table.ForeignKey(
                        name: "FK_RankingCandidateSnapshots_RankingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "RankingRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RankingClassSnapshots",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AvailableCapacity = table.Column<int>(type: "int", nullable: false),
                    InputJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankingClassSnapshots", x => new { x.RunId, x.ClassId });
                    table.CheckConstraint("CK_RankingClass_Capacity", "[ClassId]>0 AND [AvailableCapacity] BETWEEN 0 AND 1000");
                    table.ForeignKey(
                        name: "FK_RankingClassSnapshots_RankingRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "RankingRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CalculatedScores",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    PreferencePosition = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Mathematics = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    Bulgarian = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    Grade = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    IsEligible = table.Column<bool>(type: "bit", nullable: false),
                    BreakdownJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalculatedScores", x => new { x.RunId, x.ApplicationId, x.ClassId });
                    table.CheckConstraint("CK_CalculatedScore_Values", "[Score]>=0 AND [PreferencePosition] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_CalculatedScores_RankingCandidateSnapshots_RunId_ApplicationId",
                        columns: x => new { x.RunId, x.ApplicationId },
                        principalTable: "RankingCandidateSnapshots",
                        principalColumns: new[] { "RunId", "ApplicationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CalculatedScores_RankingClassSnapshots_RunId_ClassId",
                        columns: x => new { x.RunId, x.ClassId },
                        principalTable: "RankingClassSnapshots",
                        principalColumns: new[] { "RunId", "ClassId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RankingResults",
                columns: table => new
                {
                    RunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: true),
                    PreferencePosition = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankingResults", x => new { x.RunId, x.ApplicationId });
                    table.CheckConstraint("CK_RankingResult_Assignment", "([ClassId] IS NULL AND [PreferencePosition] IS NULL AND [Reason] IN ('NoEligiblePreferences','PreferencesExhausted')) OR ([ClassId] IS NOT NULL AND [PreferencePosition] BETWEEN 1 AND 100 AND [Reason]='Assigned')");
                    table.ForeignKey(
                        name: "FK_RankingResults_CalculatedScores_RunId_ApplicationId_ClassId",
                        columns: x => new { x.RunId, x.ApplicationId, x.ClassId },
                        principalTable: "CalculatedScores",
                        principalColumns: new[] { "RunId", "ApplicationId", "ClassId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RankingResults_RankingCandidateSnapshots_RunId_ApplicationId",
                        columns: x => new { x.RunId, x.ApplicationId },
                        principalTable: "RankingCandidateSnapshots",
                        principalColumns: new[] { "RunId", "ApplicationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CalculatedScores_RunId_ClassId",
                table: "CalculatedScores",
                columns: new[] { "RunId", "ClassId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExecutionLogs_RunId",
                table: "ExecutionLogs",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_InputSnapshots_RunId",
                table: "InputSnapshots",
                column: "RunId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RankingCandidateSnapshots_RunId_IdentitySubjectId",
                table: "RankingCandidateSnapshots",
                columns: new[] { "RunId", "IdentitySubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RankingCandidateSnapshots_RunId_RegistrationNumber",
                table: "RankingCandidateSnapshots",
                columns: new[] { "RunId", "RegistrationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RankingResults_RunId_ApplicationId_ClassId",
                table: "RankingResults",
                columns: new[] { "RunId", "ApplicationId", "ClassId" });

            migrationBuilder.CreateIndex(
                name: "IX_RankingRuns_CampaignId",
                table: "RankingRuns",
                column: "CampaignId",
                unique: true,
                filter: "[PublishedUtc] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RankingRuns_CampaignId_StageId_Version",
                table: "RankingRuns",
                columns: new[] { "CampaignId", "StageId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RankingRuns_RequestId",
                table: "RankingRuns",
                column: "RequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExecutionLogs");

            migrationBuilder.DropTable(
                name: "InputSnapshots");

            migrationBuilder.DropTable(
                name: "RankingResults");

            migrationBuilder.DropTable(
                name: "CalculatedScores");

            migrationBuilder.DropTable(
                name: "RankingCandidateSnapshots");

            migrationBuilder.DropTable(
                name: "RankingClassSnapshots");

            migrationBuilder.DropTable(
                name: "RankingRuns");
        }
    }
}
