using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Admission.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AdmissionConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdmissionCampaigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AcademicYearStart = table.Column<int>(type: "int", nullable: false),
                    AdmissionInformation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ConfigurationLockedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionCampaigns", x => x.Id);
                    table.CheckConstraint("CK_Campaign_State", "[Status] IN ('Draft','Active','Archived') AND ([Status] <> 'Active' OR [ConfigurationLockedUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_Campaign_Year", "[AcademicYearStart] BETWEEN 2000 AND 2200");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Operation = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResourceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangeInformation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExamSubjects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MinimumScore = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    MaximumScore = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    ResultType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamSubjects", x => x.Id);
                    table.CheckConstraint("CK_Subject_Range", "[MinimumScore] >= 0 AND [MaximumScore] > [MinimumScore] AND [MaximumScore] <= 1000");
                    table.CheckConstraint("CK_Subject_Type", "[ResultType] IN ('ExamScore','Grade')");
                });

            migrationBuilder.CreateTable(
                name: "Schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schools", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScoreFormulas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    StrategyKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    MaximumScore = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    DecimalPlaces = table.Column<int>(type: "int", nullable: false),
                    RoundingMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScoreFormulas", x => x.Id);
                    table.CheckConstraint("CK_Formula_Rounding", "[RoundingMode] IN ('ToEven','AwayFromZero')");
                    table.CheckConstraint("CK_Formula_Score", "[MaximumScore] > 0 AND [MaximumScore] <= 1000000 AND [DecimalPlaces] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_Formula_Strategy", "[StrategyKey] IN ('WeightedExams','NormalizedWeightedExams')");
                    table.CheckConstraint("CK_Formula_Version", "[Version] > 0");
                });

            migrationBuilder.CreateTable(
                name: "AdmissionStages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ApplicationsOpenUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApplicationsCloseUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewOpenUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CorrectionDeadlineUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewCloseUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RankingAvailableUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PublicationNotBeforeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionStages", x => x.Id);
                    table.CheckConstraint("CK_Stage_Dates", "[ApplicationsOpenUtc] < [ApplicationsCloseUtc] AND [ApplicationsCloseUtc] <= [ReviewOpenUtc] AND [ReviewOpenUtc] < [CorrectionDeadlineUtc] AND [CorrectionDeadlineUtc] <= [ReviewCloseUtc] AND [ReviewCloseUtc] <= [RankingAvailableUtc] AND [RankingAvailableUtc] <= [PublicationNotBeforeUtc]");
                    table.CheckConstraint("CK_Stage_Sequence", "[Sequence] > 0");
                    table.CheckConstraint("CK_Stage_Utc", "DATEPART(TZOFFSET,[ApplicationsOpenUtc])=0 AND DATEPART(TZOFFSET,[ApplicationsCloseUtc])=0 AND DATEPART(TZOFFSET,[ReviewOpenUtc])=0 AND DATEPART(TZOFFSET,[CorrectionDeadlineUtc])=0 AND DATEPART(TZOFFSET,[ReviewCloseUtc])=0 AND DATEPART(TZOFFSET,[RankingAvailableUtc])=0 AND DATEPART(TZOFFSET,[PublicationNotBeforeUtc])=0");
                    table.ForeignKey(
                        name: "FK_AdmissionStages_AdmissionCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "AdmissionCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EducationalPrograms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Specialty = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    StudyProfile = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EducationalPrograms", x => x.Id);
                    table.UniqueConstraint("AK_EducationalPrograms_Id_SchoolId", x => new { x.Id, x.SchoolId });
                    table.ForeignKey(
                        name: "FK_EducationalPrograms_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScoreFormulaComponents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ScoreFormulaId = table.Column<int>(type: "int", nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Coefficient = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScoreFormulaComponents", x => x.Id);
                    table.CheckConstraint("CK_Component_Coefficient", "[Coefficient] > 0 AND [Coefficient] <= 100");
                    table.CheckConstraint("CK_Component_Required", "[IsRequired] = 1 AND [Sequence] > 0");
                    table.ForeignKey(
                        name: "FK_ScoreFormulaComponents_ExamSubjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "ExamSubjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScoreFormulaComponents_ScoreFormulas_ScoreFormulaId",
                        column: x => x.ScoreFormulaId,
                        principalTable: "ScoreFormulas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchoolClasses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    SchoolId = table.Column<int>(type: "int", nullable: false),
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ScoreFormulaId = table.Column<int>(type: "int", nullable: false),
                    EligibilitySubjectId = table.Column<int>(type: "int", nullable: true),
                    MinimumEligibilityScore = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolClasses", x => x.Id);
                    table.CheckConstraint("CK_Class_Capacity", "[Capacity] BETWEEN 1 AND 1000");
                    table.CheckConstraint("CK_Class_Grade", "([EligibilitySubjectId] IS NULL AND [MinimumEligibilityScore] IS NULL) OR ([EligibilitySubjectId] IS NOT NULL AND [MinimumEligibilityScore] IS NOT NULL AND [MinimumEligibilityScore] BETWEEN 0 AND 1000)");
                    table.ForeignKey(
                        name: "FK_SchoolClasses_AdmissionCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "AdmissionCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolClasses_EducationalPrograms_ProgramId_SchoolId",
                        columns: x => new { x.ProgramId, x.SchoolId },
                        principalTable: "EducationalPrograms",
                        principalColumns: new[] { "Id", "SchoolId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolClasses_ExamSubjects_EligibilitySubjectId",
                        column: x => x.EligibilitySubjectId,
                        principalTable: "ExamSubjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolClasses_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolClasses_ScoreFormulas_ScoreFormulaId",
                        column: x => x.ScoreFormulaId,
                        principalTable: "ScoreFormulas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionCampaigns_AcademicYearStart_Name",
                table: "AdmissionCampaigns",
                columns: new[] { "AcademicYearStart", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionStages_CampaignId_Sequence",
                table: "AdmissionStages",
                columns: new[] { "CampaignId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ResourceType_ResourceId_CreatedUtc",
                table: "AuditLogs",
                columns: new[] { "ResourceType", "ResourceId", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EducationalPrograms_SchoolId_Code",
                table: "EducationalPrograms",
                columns: new[] { "SchoolId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamSubjects_Code",
                table: "ExamSubjects",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_CampaignId_Code",
                table: "SchoolClasses",
                columns: new[] { "CampaignId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_EligibilitySubjectId",
                table: "SchoolClasses",
                column: "EligibilitySubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_ProgramId_SchoolId",
                table: "SchoolClasses",
                columns: new[] { "ProgramId", "SchoolId" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_SchoolId",
                table: "SchoolClasses",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolClasses_ScoreFormulaId",
                table: "SchoolClasses",
                column: "ScoreFormulaId");

            migrationBuilder.CreateIndex(
                name: "IX_Schools_Code",
                table: "Schools",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScoreFormulaComponents_ScoreFormulaId_Sequence",
                table: "ScoreFormulaComponents",
                columns: new[] { "ScoreFormulaId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScoreFormulaComponents_ScoreFormulaId_SubjectId",
                table: "ScoreFormulaComponents",
                columns: new[] { "ScoreFormulaId", "SubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScoreFormulaComponents_SubjectId",
                table: "ScoreFormulaComponents",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ScoreFormulas_DefinitionId_Version",
                table: "ScoreFormulas",
                columns: new[] { "DefinitionId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdmissionStages");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "SchoolClasses");

            migrationBuilder.DropTable(
                name: "ScoreFormulaComponents");

            migrationBuilder.DropTable(
                name: "AdmissionCampaigns");

            migrationBuilder.DropTable(
                name: "EducationalPrograms");

            migrationBuilder.DropTable(
                name: "ExamSubjects");

            migrationBuilder.DropTable(
                name: "ScoreFormulas");

            migrationBuilder.DropTable(
                name: "Schools");
        }
    }
}
