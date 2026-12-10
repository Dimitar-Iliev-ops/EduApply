using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Admission.DAL.Migrations
{
    /// <inheritdoc />
    public partial class CommissionReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CandidateName",
                table: "ApplicationSubmissionSnapshots",
                type: "nvarchar(141)",
                maxLength: 141,
                nullable: false,
                computedColumnSql: "CONVERT(nvarchar(141),COALESCE(JSON_VALUE([PayloadJson],'$.PersonalInformation.FirstName'),N'')+N' '+COALESCE(JSON_VALUE([PayloadJson],'$.PersonalInformation.LastName'),N''))",
                stored: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ApplicationSubmissionSnapshots_ApplicationId_Revision",
                table: "ApplicationSubmissionSnapshots",
                columns: new[] { "ApplicationId", "Revision" });

            migrationBuilder.CreateTable(
                name: "ApplicationReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    SubmissionRevision = table.Column<int>(type: "int", nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Decision = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    StartedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationReviews", x => x.Id);
                    table.CheckConstraint("CK_Review_State", "([Status]='InProgress' AND [Decision] IS NULL AND [CompletedUtc] IS NULL AND [Comment]='') OR ([Status]='Completed' AND [Decision] IS NOT NULL AND [Decision] IN ('Approved','ReturnedForCorrection') AND [CompletedUtc] IS NOT NULL AND [CompletedUtc]>=[StartedUtc] AND ([Decision]<>'ReturnedForCorrection' OR LEN(LTRIM(RTRIM([Comment])))>=10))");
                    table.ForeignKey(
                        name: "FK_ApplicationReviews_ApplicationSubmissionSnapshots_ApplicationId_SubmissionRevision",
                        columns: x => new { x.ApplicationId, x.SubmissionRevision },
                        principalTable: "ApplicationSubmissionSnapshots",
                        principalColumns: new[] { "ApplicationId", "Revision" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationReviews_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationReviews_ApplicationId_SubmissionRevision",
                table: "ApplicationReviews",
                columns: new[] { "ApplicationId", "SubmissionRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationReviews_ReviewerId_StartedUtc",
                table: "ApplicationReviews",
                columns: new[] { "ReviewerId", "StartedUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationReviews");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ApplicationSubmissionSnapshots_ApplicationId_Revision",
                table: "ApplicationSubmissionSnapshots");

            migrationBuilder.DropColumn(
                name: "CandidateName",
                table: "ApplicationSubmissionSnapshots");
        }
    }
}
