using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduApply.Admission.DAL.Migrations
{
    /// <inheritdoc />
    public partial class ScoreStrategyConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Formula_Strategy",
                table: "ScoreFormulas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Component_Required",
                table: "ScoreFormulaComponents");

            migrationBuilder.AddColumn<int>(
                name: "EntranceSubjectId",
                table: "ScoreFormulas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumEntranceScore",
                table: "ScoreFormulas",
                type: "decimal(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PolicyVersion",
                table: "ScoreFormulas",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "FinalOnly-v1");

            migrationBuilder.AddColumn<string>(
                name: "StrategyVersion",
                table: "ScoreFormulas",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "1");

            migrationBuilder.CreateIndex(
                name: "IX_ScoreFormulas_EntranceSubjectId",
                table: "ScoreFormulas",
                column: "EntranceSubjectId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Formula_Entrance",
                table: "ScoreFormulas",
                sql: "([EntranceSubjectId] IS NULL AND [MinimumEntranceScore] IS NULL) OR ([EntranceSubjectId] IS NOT NULL AND [MinimumEntranceScore] IS NOT NULL AND [MinimumEntranceScore] BETWEEN 0 AND 1000)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Formula_Strategy",
                table: "ScoreFormulas",
                sql: "LEN([StrategyKey]) > 0 AND LEN([StrategyVersion]) > 0 AND LEN([PolicyVersion]) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Component_Required",
                table: "ScoreFormulaComponents",
                sql: "[Sequence] > 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ScoreFormulas_ExamSubjects_EntranceSubjectId",
                table: "ScoreFormulas",
                column: "EntranceSubjectId",
                principalTable: "ExamSubjects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScoreFormulas_ExamSubjects_EntranceSubjectId",
                table: "ScoreFormulas");

            migrationBuilder.DropIndex(
                name: "IX_ScoreFormulas_EntranceSubjectId",
                table: "ScoreFormulas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Formula_Entrance",
                table: "ScoreFormulas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Formula_Strategy",
                table: "ScoreFormulas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Component_Required",
                table: "ScoreFormulaComponents");

            migrationBuilder.DropColumn(
                name: "EntranceSubjectId",
                table: "ScoreFormulas");

            migrationBuilder.DropColumn(
                name: "MinimumEntranceScore",
                table: "ScoreFormulas");

            migrationBuilder.DropColumn(
                name: "PolicyVersion",
                table: "ScoreFormulas");

            migrationBuilder.DropColumn(
                name: "StrategyVersion",
                table: "ScoreFormulas");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Formula_Strategy",
                table: "ScoreFormulas",
                sql: "[StrategyKey] IN ('WeightedExams','NormalizedWeightedExams')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Component_Required",
                table: "ScoreFormulaComponents",
                sql: "[IsRequired] = 1 AND [Sequence] > 0");
        }
    }
}
