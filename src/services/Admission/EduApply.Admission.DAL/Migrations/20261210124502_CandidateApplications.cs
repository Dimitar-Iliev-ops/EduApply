using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Admission.DAL.Migrations
{
    /// <inheritdoc />
    public partial class CandidateApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "ApplicationRegistrationNumbers");

            migrationBuilder.AddColumn<string>(
                name: "AddressLine",
                table: "CandidateProfiles",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "CandidateProfiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateOfBirth",
                table: "CandidateProfiles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Revision",
                table: "CandidateProfiles",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "CandidateProfiles",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_SchoolClasses_Id_CampaignId",
                table: "SchoolClasses",
                columns: new[] { "Id", "CampaignId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AdmissionStages_Id_CampaignId",
                table: "AdmissionStages",
                columns: new[] { "Id", "CampaignId" });

            migrationBuilder.CreateTable(
                name: "Applications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationNumber = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR [ApplicationRegistrationNumbers]"),
                    CandidateProfileId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    StageId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PreviousSchoolName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AdditionalInformation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    SubmissionRevision = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Applications", x => x.Id);
                    table.UniqueConstraint("AK_Applications_Id_CampaignId", x => new { x.Id, x.CampaignId });
                    table.CheckConstraint("CK_Application_Number", "[RegistrationNumber] > 0 AND [Revision] > 0 AND [SubmissionRevision] >= 0");
                    table.CheckConstraint("CK_Application_Status", "[Status] IN ('Draft','Submitted','UnderReview','Approved','ReturnedForCorrection')");
                    table.ForeignKey(
                        name: "FK_Applications_AdmissionCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "AdmissionCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Applications_AdmissionStages_StageId_CampaignId",
                        columns: x => new { x.StageId, x.CampaignId },
                        principalTable: "AdmissionStages",
                        principalColumns: new[] { "Id", "CampaignId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Applications_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    StorageKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RemovedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CanPurgeFile = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationDocuments", x => x.Id);
                    table.CheckConstraint("CK_Document_Category", "[Category] IN ('EducationCertificate','SupportingDocument')");
                    table.CheckConstraint("CK_Document_Size", "[Length] BETWEEN 1 AND 5242880");
                    table.ForeignKey(
                        name: "FK_ApplicationDocuments_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationPreferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationPreferences", x => x.Id);
                    table.CheckConstraint("CK_Preference_Position", "[Position] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_ApplicationPreferences_Applications_ApplicationId_CampaignId",
                        columns: x => new { x.ApplicationId, x.CampaignId },
                        principalTable: "Applications",
                        principalColumns: new[] { "Id", "CampaignId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationPreferences_SchoolClasses_ClassId_CampaignId",
                        columns: x => new { x.ClassId, x.CampaignId },
                        principalTable: "SchoolClasses",
                        principalColumns: new[] { "Id", "CampaignId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ApplicationRevision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationSubmissionSnapshots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Command = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    SourceRowVersion = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationSubmissionSnapshots", x => x.Id);
                    table.CheckConstraint("CK_Submission_Json", "ISJSON([PayloadJson]) = 1 AND [Revision] > 0");
                    table.ForeignKey(
                        name: "FK_ApplicationSubmissionSnapshots_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamResults", x => x.Id);
                    table.CheckConstraint("CK_ExamResult_Score", "[Score] BETWEEN 0 AND 1000");
                    table.ForeignKey(
                        name: "FK_ExamResults_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamResults_ExamSubjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "ExamSubjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDocuments_ApplicationId_Category",
                table: "ApplicationDocuments",
                columns: new[] { "ApplicationId", "Category" },
                unique: true,
                filter: "[RemovedUtc] IS NULL AND [Category] = 'EducationCertificate'");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDocuments_StorageKey",
                table: "ApplicationDocuments",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationPreferences_ApplicationId_CampaignId",
                table: "ApplicationPreferences",
                columns: new[] { "ApplicationId", "CampaignId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationPreferences_ApplicationId_ClassId",
                table: "ApplicationPreferences",
                columns: new[] { "ApplicationId", "ClassId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationPreferences_ApplicationId_Position",
                table: "ApplicationPreferences",
                columns: new[] { "ApplicationId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationPreferences_ClassId_CampaignId",
                table: "ApplicationPreferences",
                columns: new[] { "ClassId", "CampaignId" });

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CampaignId",
                table: "Applications",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CandidateProfileId_CampaignId",
                table: "Applications",
                columns: new[] { "CandidateProfileId", "CampaignId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Applications_RegistrationNumber",
                table: "Applications",
                column: "RegistrationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Applications_StageId_CampaignId",
                table: "Applications",
                columns: new[] { "StageId", "CampaignId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_ApplicationId_Id",
                table: "ApplicationStatusHistory",
                columns: new[] { "ApplicationId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissionSnapshots_ApplicationId_RequestId",
                table: "ApplicationSubmissionSnapshots",
                columns: new[] { "ApplicationId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSubmissionSnapshots_ApplicationId_Revision",
                table: "ApplicationSubmissionSnapshots",
                columns: new[] { "ApplicationId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamResults_ApplicationId_SubjectId",
                table: "ExamResults",
                columns: new[] { "ApplicationId", "SubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamResults_SubjectId",
                table: "ExamResults",
                column: "SubjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationDocuments");

            migrationBuilder.DropTable(
                name: "ApplicationPreferences");

            migrationBuilder.DropTable(
                name: "ApplicationStatusHistory");

            migrationBuilder.DropTable(
                name: "ApplicationSubmissionSnapshots");

            migrationBuilder.DropTable(
                name: "ExamResults");

            migrationBuilder.DropTable(
                name: "Applications");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SchoolClasses_Id_CampaignId",
                table: "SchoolClasses");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AdmissionStages_Id_CampaignId",
                table: "AdmissionStages");

            migrationBuilder.DropColumn(
                name: "AddressLine",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "City",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "DateOfBirth",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "CandidateProfiles");

            migrationBuilder.DropSequence(
                name: "ApplicationRegistrationNumbers");
        }
    }
}
